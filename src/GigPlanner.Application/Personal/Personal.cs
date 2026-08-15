using GigPlanner.Application.Common;
using GigPlanner.Contracts.V1;
using GigPlanner.Domain.Catalogue;
using GigPlanner.Domain.Identity;

namespace GigPlanner.Application.Personal;

public interface IPersonalRepository
{
    Task<AppUser?> FindUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Favourite>> ListFavouritesAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken);
    Task<GigEvent?> FindEventAsync(Guid tenantId, Guid eventId, CancellationToken cancellationToken);
    Task<Favourite?> FindFavouriteAsync(Guid tenantId, Guid userId, Guid eventId, CancellationToken cancellationToken);
    void AddFavourite(Favourite favourite);
    void RemoveFavourite(Favourite favourite);
    Task<IReadOnlyList<WeekendPlanEntry>> ListPlanAsync(Guid tenantId, Guid userId, DateOnly weekend, CancellationToken cancellationToken);
    Task<WeekendPlanEntry?> FindPlanEntryAsync(Guid tenantId, Guid userId, DateOnly weekend, Guid eventId, CancellationToken cancellationToken);
    void AddPlanEntry(WeekendPlanEntry entry);
    void RemovePlanEntry(WeekendPlanEntry entry);
}

public interface IPersonalService
{
    Task<ApplicationResult<CurrentUserDto>> GetCurrentUserAsync(
        Guid actorId,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<FavouriteDto>> ListFavouritesAsync(Guid actorId, CancellationToken cancellationToken);
    Task<ApplicationResult<FavouriteDto>> AddFavouriteAsync(Guid actorId, AddFavouriteRequest request, CancellationToken cancellationToken);
    Task<ApplicationResult<bool>> RemoveFavouriteAsync(Guid actorId, Guid eventId, CancellationToken cancellationToken);
    Task<WeekendPlanDto> GetWeekendPlanAsync(Guid actorId, DateOnly weekend, CancellationToken cancellationToken);
    Task<ApplicationResult<WeekendPlanEntryDto>> AddWeekendPlanEntryAsync(
        Guid actorId,
        DateOnly weekend,
        AddWeekendPlanEntryRequest request,
        CancellationToken cancellationToken);
    Task<ApplicationResult<WeekendPlanEntryDto>> UpdateWeekendPlanEntryAsync(
        Guid actorId,
        DateOnly weekend,
        Guid eventId,
        UpdateWeekendPlanEntryRequest request,
        CancellationToken cancellationToken);
    Task<ApplicationResult<bool>> RemoveWeekendPlanEntryAsync(
        Guid actorId,
        DateOnly weekend,
        Guid eventId,
        CancellationToken cancellationToken);
}

public sealed class PersonalService(
    IPersonalRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IPersonalService
{
    public async Task<ApplicationResult<CurrentUserDto>> GetCurrentUserAsync(
        Guid actorId,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.me.get");
        var user = await repository.FindUserAsync(actorId, cancellationToken);
        return user is null
            ? ApplicationResult<CurrentUserDto>.Failure(new(
                ApplicationErrorType.Unauthorized,
                "Unknown user",
                "The authenticated user has not been provisioned in Gig Planner."))
            : ApplicationResult<CurrentUserDto>.Success(new(
                user.Id,
                user.Name,
                user.Email,
                user.AvatarUrl,
                user.Initials,
                roles));
    }

    public async Task<IReadOnlyList<FavouriteDto>> ListFavouritesAsync(
        Guid actorId,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.favourites.list");
        var items = await repository.ListFavouritesAsync(
            CompatibilityData.SydneyTenantId,
            actorId,
            cancellationToken);
        return items.Select(item => item.ToDto()).ToArray();
    }

    public async Task<ApplicationResult<FavouriteDto>> AddFavouriteAsync(
        Guid actorId,
        AddFavouriteRequest request,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.favourites.add");
        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var item = await repository.FindEventAsync(
                CompatibilityData.SydneyTenantId,
                request.EventId,
                transactionCancellationToken);
            if (item is null)
            {
                return ApplicationResult<FavouriteDto>.Failure(EventNotFound());
            }

            var favourite = await repository.FindFavouriteAsync(
                CompatibilityData.SydneyTenantId,
                actorId,
                request.EventId,
                transactionCancellationToken);
            if (favourite is null)
            {
                favourite = new Favourite
                {
                    TenantId = CompatibilityData.SydneyTenantId,
                    Tenant = item.Tenant,
                    UserId = actorId,
                    User = null!,
                    EventId = item.Id,
                    Event = item,
                    CreatedAt = timeProvider.GetUtcNow().UtcDateTime
                };
                repository.AddFavourite(favourite);
            }
            else
            {
                favourite.CreatedAt = timeProvider.GetUtcNow().UtcDateTime;
                favourite.Event = item;
            }

            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<FavouriteDto>.Success(favourite.ToDto());
        }, cancellationToken);
    }

    public async Task<ApplicationResult<bool>> RemoveFavouriteAsync(
        Guid actorId,
        Guid eventId,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.favourites.remove");
        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var favourite = await repository.FindFavouriteAsync(
                CompatibilityData.SydneyTenantId,
                actorId,
                eventId,
                transactionCancellationToken);
            if (favourite is null)
            {
                return ApplicationResult<bool>.Failure(new(
                    ApplicationErrorType.NotFound,
                    "Favourite not found",
                    "The event is not in your favourites."));
            }

            repository.RemoveFavourite(favourite);
            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<bool>.Success(true);
        }, cancellationToken);
    }

    public async Task<WeekendPlanDto> GetWeekendPlanAsync(
        Guid actorId,
        DateOnly weekend,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.plan.get");
        var entries = await repository.ListPlanAsync(
            CompatibilityData.SydneyTenantId,
            actorId,
            weekend,
            cancellationToken);
        return new WeekendPlanDto(weekend, entries.Select(item => item.ToDto()).ToArray());
    }

    public async Task<ApplicationResult<WeekendPlanEntryDto>> AddWeekendPlanEntryAsync(
        Guid actorId,
        DateOnly weekend,
        AddWeekendPlanEntryRequest request,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.plan.entry.add");
        var note = request.Note ?? "";
        var noteError = ValidateNote(note);
        if (noteError is not null) return ApplicationResult<WeekendPlanEntryDto>.Failure(noteError);

        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var item = await repository.FindEventAsync(
                CompatibilityData.SydneyTenantId,
                request.EventId,
                transactionCancellationToken);
            if (item is null) return ApplicationResult<WeekendPlanEntryDto>.Failure(EventNotFound());

            var entry = await repository.FindPlanEntryAsync(
                CompatibilityData.SydneyTenantId,
                actorId,
                weekend,
                request.EventId,
                transactionCancellationToken);
            if (entry is null)
            {
                entry = new WeekendPlanEntry
                {
                    TenantId = CompatibilityData.SydneyTenantId,
                    Tenant = item.Tenant,
                    UserId = actorId,
                    User = null!,
                    Weekend = weekend,
                    EventId = item.Id,
                    Event = item,
                    Note = note
                };
                repository.AddPlanEntry(entry);
            }
            else
            {
                entry.Note = note;
                entry.Event = item;
            }

            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<WeekendPlanEntryDto>.Success(entry.ToDto());
        }, cancellationToken);
    }

    public async Task<ApplicationResult<WeekendPlanEntryDto>> UpdateWeekendPlanEntryAsync(
        Guid actorId,
        DateOnly weekend,
        Guid eventId,
        UpdateWeekendPlanEntryRequest request,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.plan.entry.update");
        var noteError = ValidateNote(request.Note);
        if (noteError is not null) return ApplicationResult<WeekendPlanEntryDto>.Failure(noteError);

        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var entry = await repository.FindPlanEntryAsync(
                CompatibilityData.SydneyTenantId,
                actorId,
                weekend,
                eventId,
                transactionCancellationToken);
            if (entry is null)
            {
                return ApplicationResult<WeekendPlanEntryDto>.Failure(PlanEntryNotFound());
            }

            entry.Note = request.Note;
            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<WeekendPlanEntryDto>.Success(entry.ToDto());
        }, cancellationToken);
    }

    public async Task<ApplicationResult<bool>> RemoveWeekendPlanEntryAsync(
        Guid actorId,
        DateOnly weekend,
        Guid eventId,
        CancellationToken cancellationToken)
    {
        using var activity = GigPlannerDiagnostics.StartUseCase("personal.plan.entry.remove");
        return await unitOfWork.ExecuteAsync(async transactionCancellationToken =>
        {
            var entry = await repository.FindPlanEntryAsync(
                CompatibilityData.SydneyTenantId,
                actorId,
                weekend,
                eventId,
                transactionCancellationToken);
            if (entry is null)
            {
                return ApplicationResult<bool>.Failure(PlanEntryNotFound());
            }

            repository.RemovePlanEntry(entry);
            await unitOfWork.SaveChangesAsync(transactionCancellationToken);
            return ApplicationResult<bool>.Success(true);
        }, cancellationToken);
    }

    private static ApplicationError? ValidateNote(string note) => note.Length > 500
        ? new(
            ApplicationErrorType.Validation,
            "Validation failed",
            "One or more fields are invalid.",
            new Dictionary<string, string[]> { ["note"] = ["Note cannot exceed 500 characters."] })
        : null;

    private static ApplicationError EventNotFound() => new(
        ApplicationErrorType.NotFound,
        "Event not found",
        "The event no longer exists.");

    private static ApplicationError PlanEntryNotFound() => new(
        ApplicationErrorType.NotFound,
        "Plan entry not found",
        "That event is not in this plan.");
}
