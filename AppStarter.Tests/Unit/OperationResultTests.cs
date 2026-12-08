using AppStarter.Application.Services;

namespace AppStarter.Tests.Unit;

public class OperationResultTests
{
    [Fact]
    public void Succeeded_IsSuccess_AndKeepsTheReturnedId()
    {
        var result = OperationResult.Succeeded(returnId: 7);

        Assert.True(result.Success);
        Assert.Equal(OperationStatus.Succeeded, result.Status);
        Assert.Equal(7, result.ReturnId);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }

    [Theory]
    [InlineData(OperationStatus.Failed)]
    [InlineData(OperationStatus.NotFound)]
    [InlineData(OperationStatus.Unauthorized)]
    [InlineData(OperationStatus.Conflict)]
    public void EveryFailureKind_IsNotSuccess_AndHasItsStatus(OperationStatus status)
    {
        var result = status switch
        {
            OperationStatus.Failed => OperationResult.Failure("x"),
            OperationStatus.NotFound => OperationResult.NotFound("x"),
            OperationStatus.Unauthorized => OperationResult.Unauthorized("x"),
            _ => OperationResult.Conflict("x"),
        };

        Assert.False(result.Success);
        Assert.Equal(status, result.Status);
        Assert.Equal("x", result.Message);
    }

    [Fact]
    public void Generic_Succeeded_CarriesTheData()
    {
        var result = OperationResult<string>.Succeeded("hello");

        Assert.True(result.Success);
        Assert.Equal("hello", result.Data);
    }

    [Fact]
    public void Generic_Failure_HasNoData()
    {
        var result = OperationResult<string>.NotFound();

        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Equal(OperationStatus.NotFound, result.Status);
    }
}
