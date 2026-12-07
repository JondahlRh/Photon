// -----------------------------------------------------------------------------
// Author:        ChatGPT Codex
// AI Assistance: Written entirely by ChatGPT Codex.
// -----------------------------------------------------------------------------

using System.Numerics;
using Photon.Application.ViewModels;

namespace Photon.Application.Tests.ViewModels;

/// <summary>Checks the conversion and validation of editable point-light values.</summary>
public sealed class LightViewModelTests
{
    /// <summary>Provides invalid values for each RGB channel.</summary>
    public static TheoryData<int, float> InvalidColorChannels
    {
        get
        {
            var cases = new TheoryData<int, float>();
            for (int channel = 0; channel < 3; channel++)
            {
                foreach (float value in new[] { -0.01f, 1.01f, float.NaN, float.PositiveInfinity })
                {
                    cases.Add(channel, value);
                }
            }

            return cases;
        }
    }

    /// <summary>Position, RGB color, and scaled intensity reach the scene light.</summary>
    [Fact]
    public void ToPointLightPreservesPositionAndScalesEachColorChannel()
    {
        var viewModel = new LightViewModel
        {
            PositionX = 1f,
            PositionY = -2f,
            PositionZ = 3f,
            ColorR = 0.25f,
            ColorG = 0.5f,
            ColorB = 1f,
            Intensity = 4f,
        };

        var light = viewModel.ToPointLight();

        Assert.Equal(new Vector3(1f, -2f, 3f), light.Position);
        Assert.True(Vector3.Distance(new Vector3(0.1f, 0.2f, 0.4f), light.Intensity) < 1e-6f);
    }

    /// <summary>Zero intensity and black RGB values produce a valid dark light.</summary>
    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(10f, 0f)]
    public void DarkLightValuesAreAccepted(float intensity, float color)
    {
        var viewModel = new LightViewModel
        {
            Intensity = intensity,
            ColorR = color,
            ColorG = color,
            ColorB = color,
        };

        Assert.Equal(Vector3.Zero, viewModel.ToPointLight().Intensity);
    }

    /// <summary>Negative and nonfinite intensities cannot become scene lights.</summary>
    [Theory]
    [InlineData(-0.01f)]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ToPointLightRejectsInvalidIntensity(float intensity)
    {
        var viewModel = new LightViewModel { Intensity = intensity };

        Assert.Throws<ArgumentException>(() => viewModel.ToPointLight());
    }

    /// <summary>All three RGB channels must be finite and within the supported range.</summary>
    [Theory]
    [MemberData(nameof(InvalidColorChannels))]
    public void ToPointLightRejectsInvalidColorChannel(int channel, float value)
    {
        var viewModel = new LightViewModel
        {
            ColorR = channel == 0 ? value : 1f,
            ColorG = channel == 1 ? value : 1f,
            ColorB = channel == 2 ? value : 1f,
        };

        Assert.Throws<ArgumentException>(() => viewModel.ToPointLight());
    }

    /// <summary>Nonfinite positions are rejected when converting to a scene light.</summary>
    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(float.NegativeInfinity)]
    public void ToPointLightRejectsNonfinitePosition(float position)
    {
        var viewModel = new LightViewModel { PositionX = position };

        Assert.Throws<ArgumentException>(() => viewModel.ToPointLight());
    }
}
