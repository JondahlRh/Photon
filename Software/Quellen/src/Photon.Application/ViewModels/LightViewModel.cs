// -----------------------------------------------------------------------------
// Author:        BrackyDayn, Florian Hipp
// AI Assistance: ChatGPT Codex for help with editable light properties, validation, and intensity scaling.
// -----------------------------------------------------------------------------
// Reference (observable properties): https://learn.microsoft.com/en-us/dotnet/communitytoolkit/mvvm/generators/observableproperty

using System.Collections.ObjectModel;
using System.Linq;
using System.Numerics;
using CommunityToolkit.Mvvm.ComponentModel;
using Photon.Core.Scenes;

namespace Photon.Application.ViewModels;

/// <summary>
/// Provides editable position and intensity values for a point light.
/// </summary>
public sealed partial class LightViewModel : ObservableObject
{
    /// <summary>The light's world position on the X axis.</summary>
    [ObservableProperty]
    private float _positionX;

    /// <summary>The light's world position on the Y axis.</summary>
    [ObservableProperty]
    private float _positionY;

    /// <summary>The light's world position on the Z axis.</summary>
    [ObservableProperty]
    private float _positionZ;

    /// <summary>The intensity of the white light.</summary>
    [ObservableProperty]
    private float _intensity = 1f;

    /// <summary>The light's world name.</summary>
    [ObservableProperty]
    private string _name = "Light";

    /// <summary>The light's world RGB red.</summary>
    [ObservableProperty]
    private float _colorR = 1f;

    /// <summary>The light's world RGB green.</summary>
    [ObservableProperty]
    private float _colorG = 1f;

    /// <summary>The light's world RGB blue.</summary>
    [ObservableProperty]
    private float _colorB = 1f;

    /// <summary>
    /// Converts the editor intensity into the scene's linear light intensity.
    /// </summary>
    private const float IntensityScale = 0.1f;

    /// <summary>
    /// Creates an immutable point light from the current editor values.
    /// </summary>
    /// <returns>The point light used by the scene.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown if a position is not finite or the intensity is invalid.
    /// </exception>
    public PointLight ToPointLight()
    {
        if (!float.IsFinite(Intensity) || Intensity < 0f)
        {
            throw new ArgumentException("Intensity msut be finite and > 0");
        }

        if (
            !IsValidColorChannel(ColorR)
            || !IsValidColorChannel(ColorG)
            || !IsValidColorChannel(ColorB)
        )
        {
            throw new ArgumentException("Color channels must be between 0 and 1.");
        }

        var position = new Vector3(PositionX, PositionY, PositionZ);
        var color = new Vector3(ColorR, ColorG, ColorB);

        float scaledIntensity = Intensity * IntensityScale;

        return new PointLight(position, color * scaledIntensity);
    }

    /// <summary>
    /// Returns true if the value is a valid RGB value
    /// </summary>
    /// <param name="value"></param>
    /// <returns></returns>
    private static bool IsValidColorChannel(float value)
    {
        return float.IsFinite(value) && value >= 0f && value <= 1f;
    }

    /// <summary>
    /// Creates an independent copy with the same values.
    /// </summary>
    /// <returns>The copy.</returns>
    public LightViewModel Clone() =>
        new()
        {
            Name = Name,
            PositionX = PositionX,
            PositionY = PositionY,
            PositionZ = PositionZ,
            Intensity = Intensity,
            ColorR = ColorR,
            ColorG = ColorG,
            ColorB = ColorB,
        };
}
