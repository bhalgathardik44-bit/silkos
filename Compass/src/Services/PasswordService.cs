using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using Compass.Core;

namespace Compass.Services;

public sealed class PasswordService : IPasswordService
{
    private readonly ILogger<PasswordService> _logger;

    public PasswordService(ILogger<PasswordService> logger)
    {
        _logger = logger;
    }

    public async Task<bool> SavePasswordAsync(string origin, string username, string password)
    {
        try
        {
            var vault = new Windows.Security.Credentials.PasswordVault();
            var resource = $"compass://{origin}";
            
            // Remove existing
            try
            {
                var existing = vault.Retrieve(resource, username);
                vault.Remove(existing);
            }
            catch { /* Not found */ }

            // Add new
            var credential = new Windows.Security.Credentials.PasswordCredential(resource, username, password);
            vault.Add(credential);
            
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save password for {Origin}", origin);
            return false;
        }
    }

    public async Task<bool> UpdatePasswordAsync(string origin, string username, string password)
    {
        return await SavePasswordAsync(origin, username, password);
    }

    public async Task<PasswordCredential?> GetPasswordAsync(string origin, string username)
    {
        try
        {
            var vault = new Windows.Security.Credentials.PasswordVault();
            var resource = $"compass://{origin}";
            var credential = vault.Retrieve(resource, username);
            
            credential.RetrievePassword();
            return new PasswordCredential
            {
                Origin = origin,
                Username = credential.UserName,
                Password = credential.Password
            };
        }
        catch
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<PasswordCredential>> GetAllPasswordsAsync()
    {
        try
        {
            var vault = new Windows.Security.Credentials.PasswordVault();
            var credentials = vault.RetrieveAll();
            
            return credentials
                .Where(c => c.Resource.StartsWith("compass://"))
                .Select(c => 
                {
                    c.RetrievePassword();
                    return new PasswordCredential
                    {
                        Origin = c.Resource["compass://".Length..],
                        Username = c.UserName,
                        Password = c.Password
                    };
                })
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve passwords");
            return new List<PasswordCredential>();
        }
    }

    public async Task<bool> DeletePasswordAsync(string origin, string username)
    {
        try
        {
            var vault = new Windows.Security.Credentials.PasswordVault();
            var resource = $"compass://{origin}";
            var credential = vault.Retrieve(resource, username);
            vault.Remove(credential);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> DeleteAllPasswordsAsync()
    {
        try
        {
            var vault = new Windows.Security.Credentials.PasswordVault();
            var credentials = vault.RetrieveAll();
            
            foreach (var c in credentials.Where(c => c.Resource.StartsWith("compass://")))
            {
                vault.Remove(c);
            }
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete all passwords");
            return false;
        }
    }

    public async Task<PasswordCredential?> FindPasswordForUrlAsync(string url)
    {
        try
        {
            var uri = new Uri(url);
            var domain = uri.Host;
            
            var all = await GetAllPasswordsAsync();
            return all.FirstOrDefault(p => 
                p.Origin.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
                domain.EndsWith("." + p.Origin, StringComparison.OrdinalIgnoreCase));
        }
        catch
        {
            return null;
        }
    }
}

public interface IPasswordService
{
    Task<bool> SavePasswordAsync(string origin, string username, string password);
    Task<bool> UpdatePasswordAsync(string origin, string username, string password);
    Task<PasswordCredential?> GetPasswordAsync(string origin, string username);
    Task<IReadOnlyList<PasswordCredential>> GetAllPasswordsAsync();
    Task<bool> DeletePasswordAsync(string origin, string username);
    Task<bool> DeleteAllPasswordsAsync();
    Task<PasswordCredential?> FindPasswordForUrlAsync(string url);
}

public record PasswordCredential
{
    public string Origin { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}