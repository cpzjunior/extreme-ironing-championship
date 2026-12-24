using System;
using System.Numerics;
using ExtremeIroningChampionship.Core;
using Xunit;

namespace ExtremeIroningChampionship.Tests;

public class IroningTests
{
    private static readonly Vector2 Middle = new(Cloth.Width / 2f, Cloth.Height / 2f);

    private static Cloth NewCloth(GarmentKind kind = GarmentKind.TShirt) => new(GarmentTraits.Of(kind), 1f, new Random(1));

    private static IroningStation NewStation(float joltInterval = 1000f, float wobble = 0f) =>
        new(NewCloth(), wobble, 1f, joltInterval, new Random(2));

    [Fact]
    public void A_fresh_garment_is_wrinkled_and_not_burned()
    {
        var cloth = NewCloth();

        Assert.InRange(cloth.Smoothness, 0f, 0.05f);
        Assert.Equal(0f, cloth.BurnedShare);
    }

    [Fact]
    public void Ironing_smooths_and_stopping_burns()
    {
        var cloth = NewCloth();
        var before = cloth.WrinkleAt(8, 5);

        for (var i = 0; i < 20; i++)
        {
            cloth.Step(Middle, steam: false, TestTools.Step);
        }

        Assert.True(cloth.WrinkleAt(8, 5) < before);
        Assert.Equal(0f, cloth.BurnedShare);

        for (var i = 0; i < 90; i++)
        {
            cloth.Step(Middle, steam: false, TestTools.Step);
        }

        Assert.True(cloth.IsBurned(8, 5));
        Assert.True(cloth.Quality < cloth.Smoothness);
    }

    [Fact]
    public void Cloth_cools_down_without_the_iron()
    {
        var cloth = NewCloth();
        cloth.Step(Middle, steam: false, 0.5f);
        var hot = cloth.HeatAt(8, 5);

        cloth.Step(null, steam: false, 0.5f);

        Assert.True(cloth.HeatAt(8, 5) < hot);
    }

    [Fact]
    public void Stubborn_creases_need_steam()
    {
        var cloth = new Cloth(new GarmentTraits(StubbornShare: 1f, HeatRate: 0f, SmoothRate: 2f), 1f, new Random(1));

        for (var i = 0; i < 120; i++)
        {
            cloth.Step(Middle, steam: false, TestTools.Step);
        }

        Assert.Equal(Cloth.StubbornFloor, cloth.WrinkleAt(8, 5));

        for (var i = 0; i < 60; i++)
        {
            cloth.Step(Middle, steam: true, TestTools.Step);
        }

        Assert.Equal(0f, cloth.WrinkleAt(8, 5));
    }

    [Fact]
    public void A_jolt_punishes_a_pressed_iron_and_rewards_a_lifted_one()
    {
        foreach (var pressed in new[] { true, false })
        {
            var station = NewStation(joltInterval: 3f);
            var command = new AthleteCommand(Vector2.Zero, ActionHeld: pressed);
            var warned = false;
            while (true)
            {
                var step = station.Step(command, TestTools.Step);
                warned |= step.JoltWarning;
                if (step.JoltHit || step.JoltDodged)
                {
                    Assert.True(warned);
                    Assert.Equal(pressed, step.JoltHit);
                    break;
                }
            }
        }
    }

    [Fact]
    public void A_pose_counts_only_if_the_iron_stays_down()
    {
        var station = NewStation();
        station.Step(new AthleteCommand(Vector2.Zero, ActionHeld: true, TrickPressed: true), TestTools.Step);
        PoseKind? completed = null;
        for (var i = 0; i < 60; i++)
        {
            completed ??= station.Step(new AthleteCommand(Vector2.Zero, ActionHeld: true), TestTools.Step).PoseCompleted;
        }

        Assert.Equal(PoseKind.OneArm, completed);

        station.Step(new AthleteCommand(Vector2.Zero, ActionHeld: true, TrickPressed: true), TestTools.Step);
        station.Step(default, TestTools.Step);
        Assert.Null(station.Pose);
    }

    [Fact]
    public void Steam_runs_out_and_refills()
    {
        var station = NewStation();
        var steaming = new AthleteCommand(new Vector2(1f, 0f), JumpHeld: true, ActionHeld: true);
        for (var i = 0; i < 60 * 4; i++)
        {
            station.Step(steaming, TestTools.Step);
        }

        Assert.True(station.Steam < 0.15f);
        for (var i = 0; i < 60 * 7; i++)
        {
            station.Step(default, TestTools.Step);
        }

        Assert.Equal(1f, station.Steam);
    }

    [Fact]
    public void The_iron_never_leaves_the_cloth()
    {
        var station = NewStation(joltInterval: 1f, wobble: 2f);
        for (var i = 0; i < 600; i++)
        {
            station.Step(new AthleteCommand(new Vector2(1f, 1f), ActionHeld: true), TestTools.Step);
            Assert.InRange(station.Iron.X, 0f, Cloth.Width);
            Assert.InRange(station.Iron.Y, 0f, Cloth.Height);
        }
    }

    [Fact]
    public void An_abandoned_board_falls_and_costs_stability()
    {
        var setup = new BoardSetup(0.3f, new Random(1));
        var fell = false;
        for (var i = 0; i < 180 && !fell; i++)
        {
            fell = setup.Step(0f, TestTools.Step);
        }

        Assert.True(fell);
        Assert.Equal(1, setup.Fumbles);
        Assert.InRange(setup.Stability, 0.2f, 0.75f);
    }
}
