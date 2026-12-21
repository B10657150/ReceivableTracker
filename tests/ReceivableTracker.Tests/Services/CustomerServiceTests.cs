using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Services;
using ReceivableTracker.Tests.Fakes;

namespace ReceivableTracker.Tests.Services;

public class CustomerServiceTests
{
    private readonly InMemoryStore _store = new();
    private readonly CustomerService _sut;   // sut = System Under Test，被測試的對象

    public CustomerServiceTests()
    {
        _sut = new CustomerService(new FakeCustomerRepository(_store));
    }

    [Fact]
    public async Task CreateAsync_會去除前後空白且空字串存成null()
    {
        var request = new SaveCustomerRequest
        {
            Name = "  大安水電行  ",
            ContactName = "   ",
            Phone = " 02-2700-1234 ",
            PaymentTermsDays = 30
        };

        var result = await _sut.CreateAsync(request);

        Assert.True(result.Id > 0);
        Assert.Equal("大安水電行", result.Name);
        Assert.Null(result.ContactName);
        Assert.Equal("02-2700-1234", result.Phone);
        Assert.Single(_store.Customers);
    }

    [Fact]
    public async Task GetByIdAsync_客戶不存在時丟出NotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(999));
    }

    [Fact]
    public async Task UpdateAsync_會更新所有欄位()
    {
        var customer = _store.SeedCustomer("舊名稱", paymentTermsDays: 30);

        var result = await _sut.UpdateAsync(customer.Id, new SaveCustomerRequest
        {
            Name = "新名稱",
            TaxId = "12345678",
            PaymentTermsDays = 60
        });

        Assert.Equal("新名稱", result.Name);
        Assert.Equal("12345678", result.TaxId);
        Assert.Equal(60, result.PaymentTermsDays);
    }

    [Fact]
    public async Task UpdateAsync_客戶不存在時丟出NotFoundException()
    {
        var request = new SaveCustomerRequest { Name = "任何名稱" };

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(999, request));
    }

    [Fact]
    public async Task DeleteAsync_沒有請款單時可以刪除()
    {
        var customer = _store.SeedCustomer();

        await _sut.DeleteAsync(customer.Id);

        Assert.Empty(_store.Customers);
    }

    [Fact]
    public async Task DeleteAsync_已有請款單時丟出BusinessRuleException且不刪除()
    {
        var customer = _store.SeedCustomer();
        _store.Invoices.Add(new Invoice { CustomerId = customer.Id, Customer = customer, InvoiceNo = "INV-202612-0001" });

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteAsync(customer.Id));

        Assert.Contains("已有請款單", ex.Message);
        Assert.Single(_store.Customers);
    }

    [Fact]
    public async Task DeleteAsync_已有報價單時丟出BusinessRuleException()
    {
        var customer = _store.SeedCustomer();
        _store.Quotes.Add(new Quote { CustomerId = customer.Id, Customer = customer, QuoteNo = "QT-202612-0001" });

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteAsync(customer.Id));
        Assert.Single(_store.Customers);
    }

    [Fact]
    public async Task CreateAsync_會儲存地址()
    {
        var result = await _sut.CreateAsync(new SaveCustomerRequest { Name = "測試客戶", Address = " 台北市大安區 " });

        Assert.Equal("台北市大安區", result.Address);
    }

    [Fact]
    public async Task GetAllAsync_可用關鍵字搜尋()
    {
        _store.SeedCustomer("大安水電行");
        _store.SeedCustomer("信義裝潢工程");

        var result = await _sut.GetAllAsync("水電");

        Assert.Single(result);
        Assert.Equal("大安水電行", result[0].Name);
    }
}
