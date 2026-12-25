using JobTracker.Api.Data;
using Npgsql;

namespace JobTracker.Api.Tests;

public class DatabaseConnectionTests
{
    [Theory]
    [InlineData("postgresql://app:p%40ss%3Bword@db.example.com/tracker?sslmode=require&channel_binding=require")]
    [InlineData("postgres://app:p%40ss%3Bword@db.example.com:5432/tracker?sslmode=require&channel_binding=require&options=x")]
    [InlineData("Host=db.example.com; Database=tracker; Username=app; Password='p@ss;word'; SSL Mode=Require; Channel Binding=Require;")]
    [InlineData("\"Host=db.example.com;Database=tracker;Username=app;Password='p@ss;word';SSL Mode=Require;Channel Binding=Require;\";")]
    [InlineData("SSL Mode=Require;Channel Binding=Require;Host=db.example.com;Database=tracker;Username=app;Password='p@ss;word'")]
    [InlineData(" \"postgresql://app:p%40ss%3Bword@db.example.com/tracker?sslmode=require&channel_binding=require\"\n")]
    public void Both_forms_give_the_same_connection(string value)
    {
        var connection = new NpgsqlConnectionStringBuilder(DatabaseConnection.Parse(value));

        Assert.Equal("db.example.com", connection.Host);
        Assert.Equal(5432, connection.Port);
        Assert.Equal("tracker", connection.Database);
        Assert.Equal("app", connection.Username);
        Assert.Equal("p@ss;word", connection.Password);
        Assert.Equal(SslMode.Require, connection.SslMode);
        Assert.Equal(ChannelBinding.Require, connection.ChannelBinding);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("psql secret-value")]
    [InlineData("postgresql://user:secret-value@host/db?sslmode=wrong")]
    [InlineData("postgresql://user:secret-value@")]
    public void Unusable_values_are_refused_without_repeating_them(string? value)
    {
        var error = Assert.Throws<InvalidOperationException>(() => DatabaseConnection.Parse(value));

        Assert.DoesNotContain("secret-value", error.ToString());
        Assert.Contains("ConnectionStrings:Default", error.Message);
    }
}
