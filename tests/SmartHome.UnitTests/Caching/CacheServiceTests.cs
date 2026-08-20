using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SmartHome.Infrastructure.Caching;

namespace SmartHome.UnitTests.Caching;

[TestFixture]
public class CacheServiceTests
{
    private IMemoryCache _memoryCache = null!;
    private CacheService _cacheService = null!;

    [SetUp]
    public void Setup()
    {
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        var mockLogger = new Mock<ILogger<CacheService>>();
        _cacheService = new CacheService(_memoryCache, mockLogger.Object);
    }

    [TearDown]
    public void TearDown()
    {
        _memoryCache.Dispose();
    }

    [Test]
    public async Task SetAsync_And_GetAsync_ShouldStoreAndRetrieveValue()
    {
        // Act
        await _cacheService.SetAsync("test_key", "sample_value", TimeSpan.FromMinutes(1));
        var retrieved = await _cacheService.GetAsync<string>("test_key");

        // Assert
        retrieved.Should().Be("sample_value");
    }

    [Test]
    public async Task GetAsync_WhenKeyDoesNotExist_ShouldReturnDefault()
    {
        // Act
        var result = await _cacheService.GetAsync<string>("non_existent_key");

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task RemoveAsync_ShouldEvictStoredValue()
    {
        // Arrange
        await _cacheService.SetAsync("key_to_remove", 42, TimeSpan.FromMinutes(1));

        // Act
        await _cacheService.RemoveAsync("key_to_remove");
        var result = await _cacheService.GetAsync<int?>("key_to_remove");

        // Assert
        result.Should().BeNull();
    }

    [Test]
    public async Task RemoveByPrefixAsync_ShouldEvictAllMatchingKeys()
    {
        // Arrange
        await _cacheService.SetAsync("tenant_1_stats", "stats1");
        await _cacheService.SetAsync("tenant_1_analytics", "analytics1");
        await _cacheService.SetAsync("tenant_2_stats", "stats2");

        // Act
        await _cacheService.RemoveByPrefixAsync("tenant_1");

        // Assert
        (await _cacheService.GetAsync<string>("tenant_1_stats")).Should().BeNull();
        (await _cacheService.GetAsync<string>("tenant_1_analytics")).Should().BeNull();
        (await _cacheService.GetAsync<string>("tenant_2_stats")).Should().Be("stats2");
    }
}
