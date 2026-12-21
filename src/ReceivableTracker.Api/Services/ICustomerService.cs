using ReceivableTracker.Api.DTOs;

namespace ReceivableTracker.Api.Services;

public interface ICustomerService
{
    Task<List<CustomerDto>> GetAllAsync(string? keyword);
    Task<CustomerDto> GetByIdAsync(int id);
    Task<CustomerDto> CreateAsync(SaveCustomerRequest request);
    Task<CustomerDto> UpdateAsync(int id, SaveCustomerRequest request);
    Task DeleteAsync(int id);
}
