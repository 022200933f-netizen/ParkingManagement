using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using ParkingManagement.Infrastructure.Data;

namespace ParkingManagement.Tests.IntegrationMocks;

public static class DbContextMockExtensions
{
    public static Mock<ParkingDbContext> SetupMockContext()
    {
        var options = new DbContextOptionsBuilder<ParkingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var mockContext = new Mock<ParkingDbContext>(options);
        
        // Mock DatabaseFacade
        var mockDatabase = new Mock<DatabaseFacade>(mockContext.Object);
        var fakeStrategy = new FakeExecutionStrategy();
        
        mockDatabase.Setup(d => d.CreateExecutionStrategy()).Returns(fakeStrategy);
        
        var mockTransaction = new Mock<IDbContextTransaction>();
        mockDatabase.Setup(d => d.BeginTransactionAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(mockTransaction.Object);

        mockContext.Setup(c => c.Database).Returns(mockDatabase.Object);

        return mockContext;
    }
}
