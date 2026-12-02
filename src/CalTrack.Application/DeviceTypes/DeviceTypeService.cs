using CalTrack.Application.Abstractions;
using CalTrack.Application.Common;
using CalTrack.Domain.Devices;

namespace CalTrack.Application.DeviceTypes;

// DTO = "Data Transfer Object". Einfache Datenpakete für die API.
// Wir geben nie die Domain-Objekte direkt nach außen. So kann sich die Domain ändern,
// ohne dass sich die API ändert.

/// <summary>Anfrage: neue Geräteart anlegen.</summary>
public sealed record CreateDeviceTypeRequest(string Name, int CalibrationIntervalMonths);

/// <summary>Anfrage: Kalibrierintervall ändern.</summary>
public sealed record ChangeIntervalRequest(int CalibrationIntervalMonths);

/// <summary>Antwort: eine Geräteart.</summary>
public sealed record DeviceTypeDto(Guid Id, string Name, int CalibrationIntervalMonths)
{
    // Wandelt ein Domain-Objekt in ein DTO um.
    public static DeviceTypeDto From(DeviceType t) => new(t.Id, t.Name, t.CalibrationIntervalMonths);
}

/// <summary>
/// Anwendungsfälle rund um Gerätearten.
/// Ein Service ordnet die Schritte: laden, Regel prüfen, ändern, speichern.
/// Die Regeln selbst stehen in der Domain.
/// </summary>
public sealed class DeviceTypeService(IDeviceTypeRepository deviceTypes, IUnitOfWork unitOfWork)
{
    // Die Schreibweise "(IDeviceTypeRepository deviceTypes, ...)" hinter dem Klassennamen
    // heißt "primärer Konstruktor". Die Parameter stehen in der ganzen Klasse zur Verfügung.
    // ASP.NET Core füllt sie automatisch (Dependency Injection).

    public async Task<IReadOnlyList<DeviceTypeDto>> ListAsync(CancellationToken ct = default)
    {
        var all = await deviceTypes.ListAsync(ct);
        return all.Select(DeviceTypeDto.From).ToList();
    }

    public async Task<DeviceTypeDto> CreateAsync(CreateDeviceTypeRequest request, CancellationToken ct = default)
    {
        // Zuerst das Domain-Objekt bauen. Der Konstruktor prüft Name und Intervall.
        var deviceType = new DeviceType(request.Name, request.CalibrationIntervalMonths);

        if (await deviceTypes.NameExistsAsync(deviceType.Name, ct))
        {
            throw new ConflictException($"Die Geräteart \"{deviceType.Name}\" gibt es schon.");
        }

        deviceTypes.Add(deviceType);
        await unitOfWork.SaveChangesAsync(ct);
        return DeviceTypeDto.From(deviceType);
    }

    public async Task<DeviceTypeDto> ChangeIntervalAsync(Guid id, ChangeIntervalRequest request, CancellationToken ct = default)
    {
        var deviceType = await deviceTypes.GetByIdAsync(id, ct)
            ?? throw new NotFoundException("Geräteart", id);

        deviceType.ChangeCalibrationInterval(request.CalibrationIntervalMonths);
        await unitOfWork.SaveChangesAsync(ct);
        return DeviceTypeDto.From(deviceType);
    }
}
