using MDMS.Web.Models.DTOs;

namespace MDMS.Web.Models.ViewModels;

public class BillPaymentsViewModel
{
    public BillDto? Bill { get; set; }
    public List<PaymentDto> Payments { get; set; } = new();
}
