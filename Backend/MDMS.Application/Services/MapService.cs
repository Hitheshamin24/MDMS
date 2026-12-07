using MDMS.Application.Common;
using MDMS.Application.DTOs.Map;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class MapService : IMapService
{
    private readonly IZoneRepository _zoneRepository;
    private readonly IMeterRepository _meterRepository;
    private readonly IAlertRepository _alertRepository;

    public MapService(
        IZoneRepository zoneRepository,
        IMeterRepository meterRepository,
        IAlertRepository alertRepository)
    {
        _zoneRepository = zoneRepository;
        _meterRepository = meterRepository;
        _alertRepository = alertRepository;
    }

    public async Task<ServiceResult<EnterpriseMapDto>> GetMapOverviewAsync(
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.EnterpriseAdmin)
        {
            var zones = (await _zoneRepository.GetAllAsync()).ToList();
            var meters = (await _meterRepository.GetAllAsync()).ToList();
            var alerts = (await _alertRepository.GetAllAsync()).ToList();
            return ServiceResult<EnterpriseMapDto>.Success(BuildMapDto(zones, meters, alerts, includeAdminDetails: true));
        }

        if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid zoneId)
            {
                return ServiceResult<EnterpriseMapDto>.Failure(
                    "ZoneAdmin must be assigned to a zone.",
                    ServiceErrorType.Forbidden);
            }

            return await GetZoneScopedMapAsync(zoneId, actorUserId, actorRole);
        }

        if (actorRole == UserRole.Customer)
        {
            if (actorUserId is not Guid customerId)
                return ServiceResult<EnterpriseMapDto>.Failure("Forbidden.", ServiceErrorType.Forbidden);

            var customerMeters = (await _meterRepository.GetByCustomerIdAsync(customerId)).ToList();
            var customerAlerts = (await _alertRepository.GetByCustomerIdAsync(customerId)).ToList();

            var zones = new List<Zone>();
            if (actorZoneId is Guid custZoneId)
            {
                var zone = await _zoneRepository.GetByIdAsync(custZoneId);
                if (zone is not null)
                    zones.Add(zone);
            }

            return ServiceResult<EnterpriseMapDto>.Success(
                BuildMapDto(zones, customerMeters, customerAlerts, includeAdminDetails: false));
        }

        return ServiceResult<EnterpriseMapDto>.Failure("Forbidden.", ServiceErrorType.Forbidden);
    }

    public async Task<ServiceResult<EnterpriseMapDto>> GetZoneMapDetailsAsync(
        Guid zoneId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole != UserRole.EnterpriseAdmin && (!actorZoneId.HasValue || actorZoneId.Value != zoneId))
        {
            return ServiceResult<EnterpriseMapDto>.Failure(
                "You do not have permission to view map details for this zone.",
                ServiceErrorType.Forbidden);
        }

        return await GetZoneScopedMapAsync(zoneId, actorUserId, actorRole);
    }

    private async Task<ServiceResult<EnterpriseMapDto>> GetZoneScopedMapAsync(
        Guid zoneId,
        Guid? actorUserId,
        UserRole actorRole)
    {
        var zone = await _zoneRepository.GetByIdAsync(zoneId);
        if (zone is null)
            return ServiceResult<EnterpriseMapDto>.Failure("Zone not found.", ServiceErrorType.NotFound);

        if (actorRole == UserRole.Customer)
        {
            if (actorUserId is not Guid customerId)
                return ServiceResult<EnterpriseMapDto>.Failure("Forbidden.", ServiceErrorType.Forbidden);

            var meters = (await _meterRepository.GetByCustomerIdAsync(customerId))
                .Where(m => m.ZoneId == zoneId)
                .ToList();
            var alerts = (await _alertRepository.GetByCustomerIdAsync(customerId))
                .Where(a => a.ZoneId == zoneId)
                .ToList();

            return ServiceResult<EnterpriseMapDto>.Success(
                BuildMapDto([zone], meters, alerts, includeAdminDetails: false));
        }

        var zoneMeters = (await _meterRepository.GetByZoneIdAsync(zoneId)).ToList();
        var zoneAlerts = (await _alertRepository.GetByZoneIdAsync(zoneId)).ToList();

        return ServiceResult<EnterpriseMapDto>.Success(
            BuildMapDto([zone], zoneMeters, zoneAlerts, includeAdminDetails: true));
    }

    private static EnterpriseMapDto BuildMapDto(
        List<Zone> zones,
        List<Meter> meters,
        List<Alert> alerts,
        bool includeAdminDetails)
    {
        var metersByZone = meters.GroupBy(m => m.ZoneId).ToDictionary(g => g.Key, g => g.ToList());
        var openAlertsByZone = alerts
            .Where(a => a.Status != AlertStatus.Resolved)
            .GroupBy(a => a.ZoneId)
            .ToDictionary(g => g.Key, g => g.Count());

        var zoneCoords = new Dictionary<Guid, (double Lat, double Lng)>();
        var zoneMarkers = new List<MapZoneMarkerDto>(zones.Count);

        foreach (var zone in zones)
        {
            var (lat, lng) = ResolveZoneCoordinates(zone);
            zoneCoords[zone.Id] = (lat, lng);

            metersByZone.TryGetValue(zone.Id, out var zMeters);
            openAlertsByZone.TryGetValue(zone.Id, out var openAlerts);

            zoneMarkers.Add(new MapZoneMarkerDto
            {
                ZoneId = zone.Id,
                Name = zone.Name,
                Location = zone.Location,
                Pincode = zone.Pincode,
                IsActive = zone.IsActive,
                AssignedAdminName = includeAdminDetails ? zone.AssignedAdmin?.FullName : null,
                ActiveMeters = zMeters?.Count(m => m.Status == MeterStatus.Active) ?? 0,
                InactiveMeters = zMeters?.Count(m => m.Status != MeterStatus.Active) ?? 0,
                OpenAlerts = openAlerts,
                Latitude = lat,
                Longitude = lng
            });
        }

        var meterMarkers = new List<MapMeterMarkerDto>(meters.Count);
        foreach (var meter in meters)
        {
            var baseCoords = zoneCoords.TryGetValue(meter.ZoneId, out var found)
                ? found
                : (Lat: 12.9716, Lng: 77.5946);

            var (mLat, mLng) = OffsetMeterCoordinates(meter.Id, baseCoords.Lat, baseCoords.Lng);

            meterMarkers.Add(new MapMeterMarkerDto
            {
                MeterId = meter.Id,
                MeterNumber = meter.MeterNumber,
                ZoneId = meter.ZoneId,
                ZoneName = meter.Zone?.Name ?? string.Empty,
                CustomerName = includeAdminDetails ? meter.Customer?.FullName : null,
                TariffCategory = meter.TariffCategory,
                Status = meter.Status,
                Latitude = mLat,
                Longitude = mLng
            });
        }

        return new EnterpriseMapDto
        {
            Zones = zoneMarkers,
            Meters = meterMarkers
        };
    }

    private static (double Lat, double Lng) ResolveZoneCoordinates(Zone zone)
    {
        var location = zone.Location.Trim().ToLowerInvariant();
        if (location.Contains("mangalore") || zone.Pincode.StartsWith("575", StringComparison.Ordinal))
            return (12.9141, 74.8560);

        if (location.Contains("bangalore") || location.Contains("bengaluru") || zone.Pincode.StartsWith("560", StringComparison.Ordinal))
            return (12.9716, 77.5946);

        if (location.Contains("udupi") || zone.Pincode.StartsWith("576", StringComparison.Ordinal))
            return (13.3409, 74.7421);

        if (location.Contains("mysore") || location.Contains("mysuru") || zone.Pincode.StartsWith("570", StringComparison.Ordinal))
            return (12.2958, 76.6394);

        var bytes = zone.Id.ToByteArray();
        var latOffset = ((bytes[0] / 255.0) - 0.5) * 1.5;
        var lngOffset = ((bytes[1] / 255.0) - 0.5) * 1.5;
        return (Math.Round(12.97 + latOffset, 4), Math.Round(76.50 + lngOffset, 4));
    }

    private static (double Lat, double Lng) OffsetMeterCoordinates(Guid meterId, double baseLat, double baseLng)
    {
        var bytes = meterId.ToByteArray();
        var latOffset = ((bytes[0] / 255.0) - 0.5) * 0.04;
        var lngOffset = ((bytes[1] / 255.0) - 0.5) * 0.04;
        return (Math.Round(baseLat + latOffset, 6), Math.Round(baseLng + lngOffset, 6));
    }
}
