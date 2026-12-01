using Backend.Models;

namespace Backend.Application.Cases
{

    public interface ICourtCaseStore
    {
        Task AddAsync(CourtCase courtCase, CancellationToken cancellationToken);
    }
}