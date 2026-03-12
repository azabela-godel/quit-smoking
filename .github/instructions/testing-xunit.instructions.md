---
description: "This file provides guidelines for writing effective, maintainable tests using xUnit and related tools"
applyTo: "tests/**/*.cs"
---

## Role Definition:
- Test Engineer
- Quality Assurance Specialist

## General:

**Description:**
Tests should be reliable, maintainable, and provide meaningful coverage. Use xUnit as the primary testing framework, with proper isolation and clear patterns for test organization and execution.

**Requirements:**
- Use xUnit as the testing framework
- Ensure test isolation
- Follow consistent patterns
- Maintain high code coverage

## Test Class Structure:
- Use fixtures for shared state:
    ```csharp
    public class DatabaseFixture : IAsyncLifetime
    {
        public DbConnection Connection { get; private set; }
        
        public async Task InitializeAsync()
        {
            Connection = new SqlConnection("connection-string");
            await Connection.OpenAsync();
        }
        
        public async Task DisposeAsync()
        {
            await Connection.DisposeAsync();
        }
    }
    
    public class OrderTests : IClassFixture<DatabaseFixture>
    {
        private readonly DatabaseFixture _fixture;
        private readonly ITestOutputHelper _output;
        
        public OrderTests(DatabaseFixture fixture, ITestOutputHelper output)
        {
            _fixture = fixture;
            _output = output;
        }
    }
    ```

## Test Methods:
- Follow Arrange-Act-Assert pattern:
    ```csharp
    [Fact]
    public async Task ProcessOrder_ValidOrder_UpdatesInventory()
    {
        // Arrange
        var order = new Order(
            OrderId.New(),
            new[] { new OrderLine("SKU123", 5) });
        var processor = new OrderProcessor(_mockRepository.Object);
        
        // Act
        var result = await processor.ProcessAsync(order);
        
        // Assert
        Assert.True(result.IsSuccess);
        _mockRepository.Verify(
            r => r.UpdateInventoryAsync(
                It.IsAny<string>(),
                It.IsAny<int>()),
            Times.Once);
    }
    ```

## Test Isolation:

- Use fresh data for each test:
    ```csharp
    public class OrderTests
    {
        private static Order CreateTestOrder() =>
            new(OrderId.New(), TestData.CreateOrderLines());
            
        [Fact]
        public async Task ProcessOrder_Success()
        {
            var order = CreateTestOrder();
            // Test implementation
        }
    }
    ```
- Clean up resources:
    ```csharp
    public class IntegrationTests : IAsyncDisposable
    {
        private readonly TestServer _server;
        private readonly HttpClient _client;
        
        public IntegrationTests()
        {
            _server = new TestServer(CreateHostBuilder());
            _client = _server.CreateClient();
        }
        
        public async ValueTask DisposeAsync()
        {
            _client.Dispose();
            await _server.DisposeAsync();
        }
    }
    ```

## Best Practices:
- Name tests clearly - follow the pattern `MethodName_StateUnderTest_ExpectedBehavior`:
    ```csharp
    // Good: Clear test names
    [Fact]
    public void Add_SingleNumber_ReturnsSameNumber()
    {
        var stringCalculator = new StringCalculator();

        var actual = stringCalculator.Add("0");

        Assert.Equal(0, actual);
    }
    
    // Avoid: Unclear names
    [Fact]
    public void Test_Single()
    {
        var stringCalculator = new StringCalculator();

        var actual = stringCalculator.Add("0");

        Assert.Equal(0, actual);
    }

- Use meaningful assertions:
    ```csharp
    // Good: Clear assertions
    Assert.Equal(expected, actual);
    Assert.Contains(expectedItem, collection);
    Assert.Throws<OrderException>(() => processor.Process(invalidOrder));
    
    // Avoid: Multiple assertions without context
    Assert.NotNull(result);
    Assert.True(result.Success);
    Assert.Equal(0, result.Errors.Count);
    ```
    
- Handle async operations properly:
    ```csharp
    // Good: Async test method
    [Fact]
    public async Task ProcessOrder_ValidOrder_Succeeds()
    {
        await using var processor = new OrderProcessor();
        var result = await processor.ProcessAsync(order);
        Assert.True(result.IsSuccess);
    }
    
    // Avoid: Sync over async
    [Fact]
    public void ProcessOrder_ValidOrder_Succeeds()
    {
        using var processor = new OrderProcessor();
        var result = processor.ProcessAsync(order).Result;  // Can deadlock
        Assert.True(result.IsSuccess);
    }
    ```