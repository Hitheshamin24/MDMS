using MDMS.API.Controllers;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Payments;
using MDMS.Application.Interfaces;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;

namespace MDMS.Tests;

public class PaymentTests
{
    private sealed class FakePaymentRepository : IPaymentRepository
    {
        public List<Bill> Bills { get; } = new();
        public List<Payment> Payments { get; } = new();

        public Task<Bill?> GetBillWithPaymentsAsync(Guid billId)
        {
            var bill = Bills.FirstOrDefault(b => b.Id == billId);
            if (bill is not null)
            {
                bill.Payments = Payments.Where(p => p.BillId == bill.Id).ToList();
            }
            return Task.FromResult(bill);
        }

        public Task<List<Payment>> GetByBillIdAsync(Guid billId) =>
            Task.FromResult(Payments.Where(p => p.BillId == billId).OrderByDescending(p => p.PaidAt).ToList());

        public Task RecordPaymentAndUpdateBillAsync(Payment payment, Bill bill)
        {
            Payments.Add(payment);
            bill.Payments = Payments.Where(p => p.BillId == bill.Id).ToList();
            return Task.CompletedTask;
        }
    }

    private static (PaymentService Service, FakePaymentRepository Repo, FakeAuditLogService Audit) CreateSut()
    {
        var repo = new FakePaymentRepository();
        var audit = new FakeAuditLogService();
        var service = new PaymentService(repo, audit, NullLogger<PaymentService>.Instance);
        return (service, repo, audit);
    }

    [Fact]
    public async Task ProcessMockPayment_SuccessfulFullPayment_StoresPaymentUpdatesBillAndBlocksDuplicate()
    {
        var (service, repo, audit) = CreateSut();
        var customerId = Guid.NewGuid();
        var bill = new Bill
        {
            CustomerId = customerId,
            MeterId = Guid.NewGuid(),
            Amount = 650.00m,
            Status = BillStatus.Pending,
            BillingMonth = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            DueDate = new DateTime(2027, 1, 15, 0, 0, 0, DateTimeKind.Utc)
        };
        repo.Bills.Add(bill);

        var result = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.UPI, SimulateSuccess = true },
            customerId,
            UserRole.Customer);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Data);
        Assert.Equal(PaymentStatus.Succeeded, result.Data!.Status);
        Assert.Equal(BillStatus.Paid, result.Data.BillStatus);
        Assert.Equal(650.00m, result.Data.Amount);
        Assert.StartsWith("MOCK-", result.Data.PaymentReference);
        Assert.Equal(BillStatus.Paid, bill.Status);
        Assert.Single(repo.Payments);
        Assert.Contains(audit.Logs, l => l.Action == "MockPayment" && l.Status == "Success");

        // Duplicate payment on an already Paid bill must be rejected with Conflict.
        var duplicate = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.Card, SimulateSuccess = true },
            customerId,
            UserRole.Customer);

        Assert.False(duplicate.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, duplicate.ErrorType);
        Assert.Single(repo.Payments);
    }

    [Fact]
    public async Task ProcessMockPayment_SimulatedFailure_StoresFailedRecordAndPreservesBillStatus()
    {
        var (service, repo, audit) = CreateSut();
        var customerId = Guid.NewGuid();
        var bill = new Bill
        {
            CustomerId = customerId,
            MeterId = Guid.NewGuid(),
            Amount = 500.00m,
            Status = BillStatus.Overdue,
            BillingMonth = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc),
            DueDate = new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc)
        };
        repo.Bills.Add(bill);

        var failed = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest
            {
                Method = PaymentMethod.Card,
                SimulateSuccess = false,
                FailureReason = "Insufficient funds"
            },
            customerId,
            UserRole.Customer);

        Assert.True(failed.Succeeded);
        Assert.Equal(PaymentStatus.Failed, failed.Data!.Status);
        Assert.Equal("Insufficient funds", failed.Data.FailureReason);
        Assert.Equal(BillStatus.Overdue, failed.Data.BillStatus);
        Assert.Equal(BillStatus.Overdue, bill.Status);
        Assert.Contains(audit.Logs, l => l.Action == "MockPayment" && l.Status == "Failed");

        // Customer can still retry and succeed later because the failed attempt did not mark the bill Paid.
        var retry = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.NetBanking, SimulateSuccess = true },
            customerId,
            UserRole.Customer);

        Assert.True(retry.Succeeded);
        Assert.Equal(PaymentStatus.Succeeded, retry.Data!.Status);
        Assert.Equal(BillStatus.Paid, bill.Status);
        Assert.Equal(2, repo.Payments.Count);
    }

    [Fact]
    public async Task ProcessMockPayment_EnforcesCustomerOwnershipAndRoleRestrictions()
    {
        var (service, repo, _) = CreateSut();
        var ownerId = Guid.NewGuid();
        var otherCustomerId = Guid.NewGuid();
        var bill = new Bill
        {
            CustomerId = ownerId,
            MeterId = Guid.NewGuid(),
            Amount = 300.00m,
            Status = BillStatus.Pending
        };
        repo.Bills.Add(bill);

        // Another customer cannot pay someone else's bill.
        var otherAttempt = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.Wallet, SimulateSuccess = true },
            otherCustomerId,
            UserRole.Customer);
        Assert.False(otherAttempt.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, otherAttempt.ErrorType);

        // Admin cannot pay on behalf of a customer.
        var adminAttempt = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.UPI, SimulateSuccess = true },
            Guid.NewGuid(),
            UserRole.EnterpriseAdmin);
        Assert.False(adminAttempt.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, adminAttempt.ErrorType);

        Assert.Empty(repo.Payments);
    }

    [Fact]
    public async Task ProcessMockPayment_PartialThenFinalPayment_TransitionsPartiallyPaidToPaid()
    {
        var (service, repo, _) = CreateSut();
        var customerId = Guid.NewGuid();
        var bill = new Bill
        {
            CustomerId = customerId,
            MeterId = Guid.NewGuid(),
            Amount = 1000.00m,
            Status = BillStatus.Pending
        };
        repo.Bills.Add(bill);

        var partial = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.UPI, SimulateSuccess = true, Amount = 400.00m },
            customerId,
            UserRole.Customer);

        Assert.True(partial.Succeeded);
        Assert.Equal(BillStatus.PartiallyPaid, partial.Data!.BillStatus);

        // Overpaying remaining 600 must fail validation.
        var overpay = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.UPI, SimulateSuccess = true, Amount = 700.00m },
            customerId,
            UserRole.Customer);

        Assert.False(overpay.Succeeded);
        Assert.Equal(ServiceErrorType.Validation, overpay.ErrorType);

        // Paying remaining balance (omitting Amount) completes the bill.
        var finalPay = await service.ProcessMockPaymentAsync(
            bill.Id,
            new MockPaymentRequest { Method = PaymentMethod.Card, SimulateSuccess = true },
            customerId,
            UserRole.Customer);

        Assert.True(finalPay.Succeeded);
        Assert.Equal(600.00m, finalPay.Data!.Amount);
        Assert.Equal(BillStatus.Paid, bill.Status);
    }
}
