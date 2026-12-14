using CrmApp;

namespace CrmApp.Tests;

public class PricingTests
{
    [Fact]
    public void Standard_customer_pays_price_plus_vat()
    {
        var customer = new Customer { Type = "Standard" };

        var result = Pricing.Calc(customer, 100);

        Assert.Equal(125, result);
    }

    [Fact]
    public void Premium_customer_gets_ten_percent_off_before_vat()
    {
        var customer = new Customer { Type = "Premium" };

        var result = Pricing.Calc(customer, 100);

        Assert.Equal(112.5, result);
    }

    [Fact]
    public void Vip_customer_pays_105_for_a_price_of_100()
    {
        var customer = new Customer { Type = "VIP" };

        var result = Pricing.Calc(customer, 100);

        Assert.Equal(105, result);
    }

    [Fact]
    public void Unknown_customer_type_pays_standard_price()
    {
        var customer = new Customer { Type = "Unknown" };

        var result = Pricing.Calc(customer, 100);

        Assert.Equal(125, result);
    }
}

public class HelpersTests
{
    [Fact]
    public void Normal_email_is_valid()
    {
        Assert.True(Helpers.IsValidEmail("anna@example.test"));
    }

    [Fact]
    public void Email_with_only_at_sign_is_accepted()
    {
        Assert.True(Helpers.IsValidEmail("@"));
    }

    [Fact]
    public void Email_without_domain_is_invalid()
    {
        Assert.False(Helpers.IsValidEmail("anna@"));
    }

    [Fact]
    public void Email_without_at_sign_is_invalid()
    {
        Assert.False(Helpers.IsValidEmail("anna.example.test"));
    }
}

[Collection("Store")]
public class CrmServiceTests
{
    private readonly CrmService _svc = new();

    public CrmServiceTests()
    {
        Store.Customers = new List<Customer>
        {
            new Customer { Id = 1, Name = "Anna Exempel", Email = "anna@example.test", Company = "Exempel AB", DealValue = 1250.10 },
            new PremiumCustomer { Id = 2, Name = "Bo Testsson", Email = "bo@example.test", Company = "Testbolaget", Type = "Premium", DealValue = 980.20 },
        };
        Store.Notes = new List<Note>();
    }

    [Fact]
    public void Search_finds_customer_by_company()
    {
        var result = _svc.Search("testbolaget");

        Assert.Single(result);
    }

    [Fact]
    public void Search_finds_customer_by_name_in_any_case()
    {
        var result = _svc.Search("anna");

        Assert.Single(result);
    }

    [Fact]
    public void Add_after_delete_gives_the_new_customer_id_3()
    {
        _svc.Add(new Customer { Name = "Cecilia", Email = "cecilia@example.test" });
        _svc.Delete(2);

        var newCustomer = new Customer { Name = "David", Email = "david@example.test" };
        _svc.Add(newCustomer);

        Assert.Equal(3, newCustomer.Id);
    }

    [Fact]
    public void Add_gives_every_customer_a_unique_id()
    {
        _svc.Delete(1);
        _svc.Add(new Customer { Name = "Erik", Email = "erik@example.test" });
        _svc.Add(new Customer { Name = "Frida", Email = "frida@example.test" });

        var ids = _svc.GetAll().Select(c => c.Id).ToList();

        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Archiving_a_premium_customer_is_not_supported()
    {
        Assert.Throws<NotSupportedException>(() => _svc.Archive(2));
    }

    [Fact]
    public void Total_value_is_the_sum_of_all_deals()
    {
        var total = _svc.GetTotalValue();

        Assert.Equal(2230.3, total);
    }

    [Fact]
    public void Add_saves_customer_and_can_be_retrieved()
    {
        var customer = new Customer
        {
            Name = "Cecilia",
            Email = "cecilia@example.test"
        };

        _svc.Add(customer);
        var result = _svc.GetById(customer.Id);

        Assert.NotNull(result);
        Assert.Equal(customer.Name, result.Name);
        Assert.Equal(customer.Email, result.Email);
    }

    [Fact]
    public void Add_throws_when_email_already_exists()
    {
        var customer = new Customer
        {
            Name = "Cecilia",
            Email = "anna@example.test"
        };

        Assert.Throws<InvalidOperationException>(
            () => _svc.Add(customer));
    }

    [Fact]
    public void GetById_returns_null_when_customer_does_not_exist()
    {
        var result = _svc.GetById(999);

        Assert.Null(result);
    }

    [Fact]
    public void Update_changes_existing_customer_details()
    {
        var customer = new Customer
        {
            Id = 1,
            Name = "Anna Andersson",
            Email = "anna@nyttforetag.test",
            Company = "Nytt Företag AB",
            DealValue = 2000
        };

        _svc.Update(customer);
        var result = _svc.GetById(customer.Id);

        Assert.NotNull(result);
        Assert.Equal(customer.Name, result.Name);
        Assert.Equal(customer.Email, result.Email);
        Assert.Equal(customer.Company, result.Company);
        Assert.Equal(customer.DealValue, result.DealValue);
    }

    [Fact]
    public void Update_throws_when_email_is_invalid()
    {
        var customer = new Customer
        {
            Id = 1,
            Name = "Anna Exempel",
            Email = "anna.example.test"
        };

        Assert.Throws<InvalidOperationException>(
            () => _svc.Update(customer));
    }

    [Fact]
    public void Update_throws_when_name_is_empty()
    {
        var customer = new Customer
        {
            Id = 1,
            Name = "",
            Email = "anna@example.test"
        };

        Assert.Throws<InvalidOperationException>(
            () => _svc.Update(customer));
    }

    [Fact]
    public void Delete_removes_only_the_selected_customer()
    {
        _svc.Delete(1);

        Assert.Null(_svc.GetById(1));
        Assert.NotNull(_svc.GetById(2));
        Assert.Single(_svc.GetAll());
    }

    [Fact]
    public void Search_finds_correct_customer_by_name()
    {
        var result = _svc.Search("Anna");

        var customer = Assert.Single(result);
        Assert.Equal(1, customer.Id);
    }

    [Fact]
    public void Search_returns_all_customers_when_query_is_empty()
    {
        var result = _svc.Search("");

        Assert.Equal(2, result.Count);
        Assert.Contains(result, c => c.Id == 1);
        Assert.Contains(result, c => c.Id == 2);
    }

    [Fact]
    public void Search_returns_empty_list_when_no_customer_matches()
    {
        var result = _svc.Search("Unknown");

        Assert.Empty(result);
    }

    [Fact]
    public void Archive_sets_customer_status_to_archived()
    {
        _svc.Archive(1);

        var customer = _svc.GetById(1);

        Assert.NotNull(customer);
        Assert.Equal("Arkiverad", customer.Status);
    }

    [Fact]
    public void Archive_allows_customer_with_premium_type()
    {
        var customer = new Customer
        {
            Name = "Johanna",
            Email = "johanna@example.test",
            Type = "Premium"
        };

        _svc.Add(customer);
        _svc.Archive(customer.Id);

        var result = _svc.GetById(customer.Id);

        Assert.NotNull(result);
        Assert.Equal("Arkiverad", result.Status);
    }

    [Fact]
    public void AddNote_saves_note_and_can_be_retrieved()
    {
        var note = new Note
        {
            CustomerId = 1,
            Text = "Följ upp offert",
            Due = new DateTime(2026, 12, 20)
        };

        _svc.AddNote(note);

        var result = Assert.Single(_svc.GetNotes());

        Assert.Equal(note.CustomerId, result.CustomerId);
        Assert.Equal(note.Text, result.Text);
        Assert.Equal(note.Due, result.Due);
        Assert.Equal(1, result.Id);
    }

    [Fact]
    public void DeleteNote_removes_only_the_selected_note()
    {
        var firstNote = new Note
        {
            CustomerId = 1,
            Text = "Följ upp offert"
        };

        var secondNote = new Note
        {
            CustomerId = 2,
            Text = "Boka möte"
        };

        _svc.AddNote(firstNote);
        _svc.AddNote(secondNote);

        _svc.DeleteNote(firstNote.Id);

        var result = Assert.Single(_svc.GetNotes());

        Assert.Equal(secondNote.Id, result.Id);
        Assert.Equal(secondNote.Text, result.Text);
    }

    [Fact]
    public void Stats_returns_customer_count_and_average_by_status()
    {
        Store.Customers = new List<Customer>
    {
        new Customer { Status = "Active", DealValue = 1000 },
        new Customer { Status = "Active", DealValue = 2000 },
        new Customer { Status = "Lead", DealValue = 500 },
        new Customer { Status = "Lost", DealValue = 300 }
    };

        var result = _svc.Stats();

        Assert.Equal(
            "Active: 2 st, snitt 1500\n" +
            "Lead: 1 st, snitt 500\n" +
            "Lost: 1 st, snitt 300\n",
            result);
    }
}
