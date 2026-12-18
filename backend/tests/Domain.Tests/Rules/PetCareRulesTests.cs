using DevMania.Domain.Common;
using DevMania.Domain.Entities;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

/// <summary>Cuidado com os pets (seção 13.4 e Apêndice A.9).</summary>
public class PetCareRulesTests
{
    private static readonly DateTime T0 = new(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid User = Guid.NewGuid();

    [Fact]
    public void NewPet_StartsFull_AndHappy()
    {
        var pet = PetState.Adopt(User, 9, T0);
        Assert.Equal((100, 100), (pet.HungerNow(T0), pet.HappinessNow(T0)));
        Assert.False(pet.IsSad(T0));
    }

    [Theory]
    [InlineData(0.5, 100)]
    [InlineData(1, 98)]
    [InlineData(10, 80)]
    [InlineData(49.9, 2)]
    [InlineData(500, 0)]
    public void HungerAndHappiness_DropTwoPerHour_NeverBelowZero(double hours, int expected)
    {
        var pet = PetState.Adopt(User, 9, T0);
        Assert.Equal(expected, pet.HungerNow(T0.AddHours(hours)));
        Assert.Equal(expected, pet.HappinessNow(T0.AddHours(hours)));
    }

    [Fact]
    public void BelowThirty_ThePetIsSad()
    {
        var pet = PetState.Adopt(User, 9, T0);
        Assert.False(pet.IsSad(T0.AddHours(35))); // 30
        Assert.True(pet.IsSad(T0.AddHours(36)));  // 28
    }

    [Fact]
    public void Feed_AddsForty_UpToOneHundred()
    {
        var pet = PetState.Adopt(User, 9, T0);
        pet.Feed(T0.AddHours(30)); // 40 + 40
        Assert.Equal(80, pet.HungerNow(T0.AddHours(30)));

        pet.Feed(T0.AddHours(30));
        Assert.Equal(100, pet.HungerNow(T0.AddHours(30)));
    }

    [Fact]
    public void Feeding_DoesNotResetTheHourInProgress()
    {
        var pet = PetState.Adopt(User, 9, T0);
        pet.Feed(T0.AddMinutes(59));

        // A hora que começou às 12h fecha às 13h, mesmo com o pet alimentado às 12h59.
        Assert.Equal(98, pet.HungerNow(T0.AddHours(1)));
    }

    [Fact]
    public void Play_AddsThirty_OncePerHour()
    {
        var pet = PetState.Adopt(User, 9, T0);
        var later = T0.AddHours(20); // 60
        pet.Play(later);
        Assert.Equal(90, pet.HappinessNow(later));
        Assert.Equal(later.AddHours(1), pet.CanPlayAt(later.AddMinutes(10)));

        var ex = Assert.Throws<DomainException>(() => pet.Play(later.AddMinutes(30)));
        Assert.Equal("pet_tired", ex.Code);

        pet.Play(later.AddHours(1));
        Assert.Equal(100, pet.HappinessNow(later.AddHours(1)));
        Assert.Null(pet.CanPlayAt(later.AddHours(2)));
    }
}
