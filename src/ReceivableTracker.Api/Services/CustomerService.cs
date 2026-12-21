using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Api.Services;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _repo;

    public CustomerService(ICustomerRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<CustomerDto>> GetAllAsync(string? keyword)
    {
        var customers = await _repo.GetAllAsync(keyword);
        return customers.Select(ToDto).ToList();
    }

    public async Task<CustomerDto> GetByIdAsync(int id)
    {
        var customer = await GetEntityOrThrowAsync(id);
        return ToDto(customer);
    }

    public async Task<CustomerDto> CreateAsync(SaveCustomerRequest request)
    {
        var customer = new Customer { CreatedAt = DateTime.UtcNow };
        Apply(customer, request);

        await _repo.AddAsync(customer);
        await _repo.SaveChangesAsync();

        return ToDto(customer);
    }

    public async Task<CustomerDto> UpdateAsync(int id, SaveCustomerRequest request)
    {
        var customer = await GetEntityOrThrowAsync(id);
        Apply(customer, request);

        await _repo.SaveChangesAsync();
        return ToDto(customer);
    }

    public async Task DeleteAsync(int id)
    {
        var customer = await GetEntityOrThrowAsync(id);

        if (await _repo.HasInvoicesAsync(id) || await _repo.HasQuotesAsync(id))
            throw new BusinessRuleException("此客戶已有請款單或報價單，無法刪除。");

        _repo.Remove(customer);
        await _repo.SaveChangesAsync();
    }

    private async Task<Customer> GetEntityOrThrowAsync(int id) =>
        await _repo.GetByIdAsync(id)
        ?? throw new NotFoundException($"找不到客戶（Id = {id}）。");

    /// <summary>把 Request 的值套到 Entity 上，新增和修改共用</summary>
    private static void Apply(Customer customer, SaveCustomerRequest r)
    {
        customer.Name = r.Name.Trim();
        customer.ContactName = NullIfEmpty(r.ContactName);
        customer.Phone = NullIfEmpty(r.Phone);
        customer.Email = NullIfEmpty(r.Email);
        customer.TaxId = NullIfEmpty(r.TaxId);
        customer.PaymentTermsDays = r.PaymentTermsDays;
        customer.Address = NullIfEmpty(r.Address);
    }

    private static string? NullIfEmpty(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static CustomerDto ToDto(Customer c) => new(
        c.Id, c.Name, c.ContactName, c.Phone, c.Email, c.TaxId, c.PaymentTermsDays, c.CreatedAt, c.Address);
}
