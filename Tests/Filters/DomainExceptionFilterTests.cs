using ErrorHandlingDemo.Server.Exceptions;
using ErrorHandlingDemo.Server.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace ErrorHandlingDemo.Tests.Filters;

/// <summary>
/// M3C05: Unit tests for DomainExceptionFilter.
/// Demonstrates how to test exception filters in isolation.
/// </summary>
public class DomainExceptionFilterTests
{
    private readonly DomainExceptionFilter _filter;

    public DomainExceptionFilterTests()
    {
        var logger = LoggerFactory
            .Create(builder => builder.AddConsole())
            .CreateLogger<DomainExceptionFilter>();
        _filter = new DomainExceptionFilter(logger);
    }

    [Fact]
    public void NotFoundException_Returns404()
    {
        // Arrange
        var context = CreateExceptionContext(new NotFoundException("Order 42 not found"));

        // Act
        _filter.OnException(context);

        // Assert
        Assert.True(context.ExceptionHandled);
        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(StatusCodes.Status404NotFound, result.StatusCode);

        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal("Resource not found", problem.Title);
        Assert.Equal("Order 42 not found", problem.Detail);
    }

    [Fact]
    public void BusinessRuleException_Returns422()
    {
        // Arrange
        var context = CreateExceptionContext(
            new BusinessRuleException("Quantity exceeds available stock"));

        // Act
        _filter.OnException(context);

        // Assert
        Assert.True(context.ExceptionHandled);
        var result = Assert.IsType<ObjectResult>(context.Result);
        Assert.Equal(StatusCodes.Status422UnprocessableEntity, result.StatusCode);

        var problem = Assert.IsType<ProblemDetails>(result.Value);
        Assert.Equal("Business rule violation", problem.Title);
    }

    [Fact]
    public void UnknownException_IsNotHandled()
    {
        // Arrange
        var context = CreateExceptionContext(new InvalidOperationException("Something broke"));

        // Act
        _filter.OnException(context);

        // Assert — filter should NOT handle unknown exceptions
        Assert.False(context.ExceptionHandled);
        Assert.Null(context.Result);
    }

    private static ExceptionContext CreateExceptionContext(Exception exception)
    {
        var httpContext = new DefaultHttpContext();
        var actionContext = new ActionContext(
            httpContext,
            new RouteData(),
            new ActionDescriptor());

        return new ExceptionContext(actionContext, new List<IFilterMetadata>())
        {
            Exception = exception
        };
    }
}
