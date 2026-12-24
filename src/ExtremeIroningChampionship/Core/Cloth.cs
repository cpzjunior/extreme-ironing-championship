using System;
using System.Numerics;

namespace ExtremeIroningChampionship.Core;

/// <summary>What makes a garment easy or hard to iron.</summary>
/// <param name="StubbornShare">Share of the cloth with creases that only give in to steam (0 to 1).</param>
/// <param name="HeatRate">How fast the cloth heats under the iron (1 = burns after one second).</param>
/// <param name="SmoothRate">How fast creases disappear under the iron, per second.</param>
public sealed record GarmentTraits(float StubbornShare, float HeatRate, float SmoothRate)
{
    /// <summary>Traits of a garment.</summary>
    /// <param name="kind">The garment.</param>
    public static GarmentTraits Of(GarmentKind kind) => kind switch
    {
        GarmentKind.DressShirt => new GarmentTraits(0.22f, 0.8f, 1.25f),
        GarmentKind.SilkDress => new GarmentTraits(0.1f, 1.05f, 1.4f),
        GarmentKind.Tuxedo => new GarmentTraits(0.3f, 1f, 1.25f),
        _ => new GarmentTraits(0f, 0.7f, 1.4f),
    };
}

/// <summary>
/// The garment on the board: a grid of cells, each with creases and heat. A grid is far
/// simpler than simulating fabric, and it is all the judges need.
/// </summary>
public sealed class Cloth
{
    /// <summary>Cells from left to right.</summary>
    public const int Columns = 16;

    /// <summary>Cells from top to bottom.</summary>
    public const int Rows = 10;

    /// <summary>Size of a cell in cloth units.</summary>
    public const float CellSize = 40f;

    /// <summary>Width of the cloth.</summary>
    public const float Width = Columns * CellSize;

    /// <summary>Height of the cloth.</summary>
    public const float Height = Rows * CellSize;

    /// <summary>Creases of a stubborn cell never go below this without steam.</summary>
    public const float StubbornFloor = 0.55f;

    /// <summary>Heat lost per second by cells away from the iron.</summary>
    private const float CoolingRate = 0.45f;

    /// <summary>How much faster creases disappear with steam.</summary>
    private const float SteamBoost = 1.8f;

    /// <summary>Quality lost per burned share of the cloth: one burn ruins more than one crease.</summary>
    private const float BurnPenalty = 2.5f;

    private readonly float[] _wrinkles = new float[Columns * Rows];
    private readonly float[] _heat = new float[Columns * Rows];
    private readonly bool[] _stubborn = new bool[Columns * Rows];
    private readonly bool[] _burned = new bool[Columns * Rows];
    private readonly GarmentTraits _traits;
    private readonly float _heatScale;

    /// <summary>Creates a wrinkled garment.</summary>
    /// <param name="traits">What the garment is like.</param>
    /// <param name="heatScale">Heat multiplier of the rules.</param>
    /// <param name="random">Seeded source of the creases.</param>
    public Cloth(GarmentTraits traits, float heatScale, Random random)
    {
        _traits = traits;
        _heatScale = heatScale;
        for (var i = 0; i < _wrinkles.Length; i++)
        {
            _wrinkles[i] = 0.7f + 0.3f * random.NextSingle();
            _stubborn[i] = random.NextSingle() < traits.StubbornShare;
        }
    }

    /// <summary>Share of the cloth that is burned, from 0 to 1.</summary>
    public float BurnedShare
    {
        get
        {
            var burned = 0;
            foreach (var cell in _burned)
            {
                burned += cell ? 1 : 0;
            }

            return burned / (float)_burned.Length;
        }
    }

    /// <summary>How smooth the garment is, from 0 (as it came) to 1 (flawless), ignoring burns.</summary>
    public float Smoothness
    {
        get
        {
            var total = 0f;
            foreach (var wrinkle in _wrinkles)
            {
                total += wrinkle;
            }

            // 0.85 is the average of a fresh garment (0.7 to 1).
            return Math.Clamp(1f - total / (_wrinkles.Length * 0.85f), 0f, 1f);
        }
    }

    /// <summary>What the judges see: smoothness minus burns, from 0 to 1.</summary>
    public float Quality => Math.Clamp(Smoothness - BurnedShare * BurnPenalty, 0f, 1f);

    /// <summary>Creases of a cell, from 0 to 1.</summary>
    /// <param name="column">Column of the cell.</param>
    /// <param name="row">Row of the cell.</param>
    public float WrinkleAt(int column, int row) => _wrinkles[Index(column, row)];

    /// <summary>Heat of a cell, from 0 to 1 (1 burns).</summary>
    /// <param name="column">Column of the cell.</param>
    /// <param name="row">Row of the cell.</param>
    public float HeatAt(int column, int row) => _heat[Index(column, row)];

    /// <summary>True if the cell is burned forever.</summary>
    /// <param name="column">Column of the cell.</param>
    /// <param name="row">Row of the cell.</param>
    public bool IsBurned(int column, int row) => _burned[Index(column, row)];

    /// <summary>True if the cell still needs steam.</summary>
    /// <param name="column">Column of the cell.</param>
    /// <param name="row">Row of the cell.</param>
    public bool NeedsSteam(int column, int row) => _stubborn[Index(column, row)] && _wrinkles[Index(column, row)] > 0.05f;

    /// <summary>One step of ironing.</summary>
    /// <param name="iron">Center of the iron in cloth units, or null if it is lifted.</param>
    /// <param name="steam">True while steam is coming out.</param>
    /// <param name="deltaSeconds">Step duration.</param>
    /// <returns>How many cells burned in this step.</returns>
    public int Step(Vector2? iron, bool steam, float deltaSeconds)
    {
        var burned = 0;
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                var i = Index(column, row);
                if (iron is not { } center || !IsUnder(center, column, row))
                {
                    _heat[i] = MathF.Max(0f, _heat[i] - CoolingRate * deltaSeconds);
                    continue;
                }

                var floor = _stubborn[i] && !steam ? MathF.Min(StubbornFloor, _wrinkles[i]) : 0f;
                var rate = _traits.SmoothRate * (steam ? SteamBoost : 1f);
                _wrinkles[i] = MathF.Max(floor, _wrinkles[i] - rate * deltaSeconds);
                _heat[i] += _traits.HeatRate * _heatScale * deltaSeconds;

                if (_heat[i] >= 1f)
                {
                    _heat[i] = 1f;
                    if (!_burned[i])
                    {
                        _burned[i] = true;
                        burned++;
                    }
                }
            }
        }

        return burned;
    }

    /// <summary>Adds creases around a point: the iron slipped.</summary>
    /// <param name="center">Center of the iron.</param>
    /// <param name="amount">Creases added to each cell under it.</param>
    public void Crumple(Vector2 center, float amount)
    {
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                if (IsUnder(center, column, row))
                {
                    var i = Index(column, row);
                    _wrinkles[i] = MathF.Min(1f, _wrinkles[i] + amount);
                }
            }
        }
    }

    /// <summary>True if the middle of a cell is under the iron (an ellipse).</summary>
    /// <param name="center">Center of the iron.</param>
    /// <param name="column">Column of the cell.</param>
    /// <param name="row">Row of the cell.</param>
    public static bool IsUnder(Vector2 center, int column, int row)
    {
        var dx = ((column + 0.5f) * CellSize - center.X) / IroningStation.IronHalfWidth;
        var dy = ((row + 0.5f) * CellSize - center.Y) / IroningStation.IronHalfHeight;
        return dx * dx + dy * dy <= 1f;
    }

    /// <summary>Position of a cell in the arrays.</summary>
    private static int Index(int column, int row) => row * Columns + column;
}
