using System.ComponentModel.DataAnnotations;
using Kursplassen.Dtos;

namespace TestProject1;

public class RegisterRequestTests
{
    [Theory]
    [InlineData(5, false)]
    [InlineData(6, true)]
    [InlineData(128, true)]
    [InlineData(129, false)]
    public void PasswordLengthMustBeWithinRegistrationLimits(int length, bool expected)
    {
        var request = new RegisterRequest
        {
            Email = "participant@example.com",
            DisplayName = "Test Participant",
            Password = new string('a', length)
        };

        var isValid = Validator.TryValidateObject(
            request, new ValidationContext(request), null, validateAllProperties: true);

        Assert.Equal(expected, isValid);
    }
}