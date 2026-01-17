using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.IdGenerators;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using UserManagement.Domain.Entities;
using UserManagement.Domain.Repositories;
using UserManagement.Domain.ValueObjects;

namespace UserManagement.Infrastructure.Persistence.Repositories;

public class MongoUserRepository : IUserRepository
{
    private readonly IMongoCollection<User> _users;

    public MongoUserRepository(IOptions<MongoSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _users = database.GetCollection<User>(settings.Value.UsersCollectionName);

        RegisterMappings();
    }

    private static bool _mappingsRegistered = false;
    private static void RegisterMappings()
    {
        if (_mappingsRegistered) return;
        
        BsonClassMap.RegisterClassMap<User>(cm =>
        {
            cm.AutoMap();
            cm.MapIdProperty(c => c.Id).SetIdGenerator(GuidGenerator.Instance);
            cm.MapProperty(c => c.Email);
            cm.MapProperty(c => c.Phone);
            cm.MapProperty(c => c.FullName);
            cm.MapProperty(c => c.PasswordHash);
            cm.MapProperty(c => c.Roles);
            cm.SetIgnoreExtraElements(true);
        });

        // Map Value Objects
        BsonClassMap.RegisterClassMap<Email>(cm => { cm.AutoMap(); cm.MapConstructor(typeof(Email).GetConstructors()[0], "Value"); });
        BsonClassMap.RegisterClassMap<Phone>(cm => { cm.AutoMap(); cm.MapConstructor(typeof(Phone).GetConstructors()[0], "Value"); });
        BsonClassMap.RegisterClassMap<FullName>(cm => { cm.AutoMap(); cm.MapConstructor(typeof(FullName).GetConstructors()[0], "Value"); });
        BsonClassMap.RegisterClassMap<PasswordHash>(cm => { cm.AutoMap(); cm.MapConstructor(typeof(PasswordHash).GetConstructors()[0], "Value"); });

        _mappingsRegistered = true;
    }

    public async Task<User?> GetByIdAsync(Guid id)
    {
        return await _users.Find(u => u.Id == id).FirstOrDefaultAsync();
    }

    public async Task<User?> GetByEmailAsync(string normalizedEmail)
    {
        // Note: normalizedEmail is what we store and query
        return await _users.Find(u => u.Email.NormalizedValue == normalizedEmail).FirstOrDefaultAsync();
    }

    public async Task<User?> GetByUsernameAsync(string username)
    {
        return await _users.Find(u => u.Username == username).FirstOrDefaultAsync();
    }

    public async Task<User?> GetByPhoneAsync(string phone)
    {
        return await _users.Find(u => u.Phone.Value == phone).FirstOrDefaultAsync();
    }

    public async Task AddAsync(User user)
    {
        await _users.InsertOneAsync(user);
    }

    public async Task UpdateAsync(User user)
    {
        // Optimistic concurrency check could be done via ReplaceOne result or Filter
        var filter = Builders<User>.Filter.And(
            Builders<User>.Filter.Eq(u => u.Id, user.Id),
            Builders<User>.Filter.Eq(u => u.Version, user.Version - 1) // Version was incremented in Domain
        );

        var result = await _users.ReplaceOneAsync(filter, user);
        
        if (result.ModifiedCount == 0)
        {
            throw new InvalidOperationException("Concurrency conflict or user not found during update.");
        }
    }

    public async Task<(IEnumerable<User> Users, long TotalCount)> SearchAsync(
        string? searchTerm, 
        string? status, 
        int page, 
        int pageSize, 
        string? sortBy, 
        bool sortDescending)
    {
        var builder = Builders<User>.Filter;
        var filter = builder.Empty;

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            filter &= builder.Or(
                builder.Regex(u => u.Username, new BsonRegularExpression(searchTerm, "i")),
                builder.Regex(u => u.FullName.Value, new BsonRegularExpression(searchTerm, "i")),
                builder.Regex(u => u.Email.Value, new BsonRegularExpression(searchTerm, "i"))
            );
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            filter &= builder.Eq(u => u.Status.ToString(), status);
        }

        var query = _users.Find(filter);

        if (!string.IsNullOrWhiteSpace(sortBy))
        {
            var sort = sortDescending 
                ? Builders<User>.Sort.Descending(sortBy) 
                : Builders<User>.Sort.Ascending(sortBy);
            query = query.Sort(sort);
        }

        var totalCount = await _users.CountDocumentsAsync(filter);
        var users = await query
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();

        return (users, totalCount);
    }
}
