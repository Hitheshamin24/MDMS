using MDMS.Application.DTOs.MeterCommands;

namespace MDMS.Application.Interfaces;

public interface IMeterCommandPublisher
{
    Task<IReadOnlyList<Guid>> PublishCommandsAsync(
        IReadOnlyCollection<MeterCommandMessage> messages,
        CancellationToken cancellationToken = default);
}
