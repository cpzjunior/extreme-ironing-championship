using System;
using System.Linq;
using ExtremeIroningChampionship.Core;
using ExtremeIroningChampionship.Input;
using ExtremeIroningChampionship.Rendering;
using Microsoft.Xna.Framework;
using Xunit;
using NVector2 = System.Numerics.Vector2;

namespace ExtremeIroningChampionship.Tests;

public class TouchAthleteTests
{
    private static readonly Vector2 Thumb = new(200f, 560f);

    private readonly TouchAthlete _fingers = new();

    private static TouchPoint Finger(int id, Vector2 position, bool started = false) => new(id, started, position);

    private AthleteCommand Read(Performance performance, params TouchPoint[] touches) => _fingers.Read(touches, performance);

    /// <summary>An event at the ironing, with the fingers already told about it.</summary>
    private Performance Ironing()
    {
        var performance = TestTools.Started();
        Read(performance);
        performance.GoTo(StationRisk.Safe);
        performance.Step(new AthleteCommand(default, ActionPressed: true), TestTools.Step);
        for (var i = 0; i < 6000 && performance.Phase == PerformancePhase.Setup; i++)
        {
            var board = performance.Setup!;
            performance.Step(new AthleteCommand(new NVector2(board.Tilt + 0.5f * board.TiltSpeed > 0f ? -1f : 1f, 0f)), TestTools.Step);
        }

        Assert.Equal(PerformancePhase.Ironing, performance.Phase);
        return performance;
    }

    [Theory]
    [InlineData(1f, 0.1f, 1f, 0f)]
    [InlineData(1f, -0.5f, 1f, 0f)]
    [InlineData(0.7f, -0.7f, 1f, -1f)]
    [InlineData(0.2f, -1f, 0f, -1f)]
    [InlineData(-0.3f, 0.02f, -1f, 0f)]
    public void The_stick_works_like_the_arrow_keys(float x, float y, float expectedX, float expectedY) =>
        Assert.Equal(new NVector2(expectedX, expectedY), TouchAthlete.Snap(new NVector2(x, y)));

    [Fact]
    public void Two_thumbs_run_jump_and_do_a_somersault()
    {
        var performance = TestTools.Started();
        Read(performance, Finger(1, Thumb, started: true));

        var jump = Read(performance, Finger(1, Thumb + new Vector2(60f, 0f)), Finger(2, TouchLayout.Jump, started: true));
        Assert.Equal(new AthleteCommand(new NVector2(1f, 0f), JumpPressed: true, JumpHeld: true), jump);

        var held = Read(performance, Finger(1, Thumb + new Vector2(60f, 0f)), Finger(2, TouchLayout.Jump));
        Assert.False(held.JumpPressed);
        Assert.True(held.JumpHeld);

        var trick = Read(performance, Finger(1, Thumb + new Vector2(30f, -60f)), Finger(3, TouchLayout.Trick, started: true));
        Assert.True(trick.TrickPressed);
        Assert.False(trick.JumpHeld);
        Assert.Equal(-1f, trick.Move.Y);
    }

    [Fact]
    public void A_finger_may_get_ready_during_the_countdown()
    {
        var performance = new Performance(RulesCatalog.For(Discipline.Forest), 1, new Core.Events.EventBus());
        Read(performance, Finger(1, Thumb, started: true));
        performance.Run(default, Performance.CountdownSeconds + 0.1f);

        Assert.Equal(1f, Read(performance, Finger(1, Thumb + new Vector2(60f, 0f))).Move.X);
    }

    [Fact]
    public void The_board_is_only_set_up_at_a_station()
    {
        var performance = TestTools.Started();
        Assert.False(Read(performance, Finger(1, TouchLayout.SetUp, started: true)).ActionPressed);

        performance.GoTo(StationRisk.Safe);
        Assert.True(Read(performance, Finger(2, TouchLayout.SetUp, started: true)).ActionPressed);
    }

    [Fact]
    public void Each_half_of_the_screen_pushes_the_board_and_both_cancel_out()
    {
        var performance = TestTools.Started();
        performance.GoTo(StationRisk.Safe);
        Read(performance, Finger(1, Thumb, started: true));
        performance.Step(new AthleteCommand(default, ActionPressed: true), TestTools.Step);

        Assert.Equal(0f, Read(performance, Finger(1, Thumb)).Move.X);
        Assert.Equal(-1f, Read(performance, Finger(2, new Vector2(-60f, 300f), started: true)).Move.X);
        Assert.Equal(0f, Read(performance, Finger(2, new Vector2(-60f, 300f)), Finger(3, TouchLayout.PushRight, started: true)).Move.X);
        Assert.Equal(1f, Read(performance, Finger(3, TouchLayout.PushRight)).Move.X);
    }

    [Fact]
    public void The_iron_follows_a_new_finger_and_lifts_with_it()
    {
        var performance = Ironing();
        var right = IroningView.ClothToScreen(performance.Station!.Iron + new NVector2(200f, 0f)) - TouchLayout.IronOffset;

        // This finger was already down when the ironing started.
        Assert.False(Read(performance, Finger(1, right)).ActionHeld);

        var iron = Read(performance, Finger(2, right, started: true));
        Assert.True(iron.ActionHeld);
        Assert.Equal(1f, iron.Move.X, 0.01f);
        Assert.Equal(0f, iron.Move.Y, 0.01f);

        Assert.Equal(default, Read(performance));
    }

    [Fact]
    public void Steam_and_poses_do_not_stop_the_ironing()
    {
        var performance = Ironing();
        var cloth = new Vector2(1000f, 600f);
        Read(performance, Finger(1, cloth, started: true));

        Assert.True(Read(performance, Finger(1, cloth), Finger(2, TouchLayout.Steam, started: true)) is { JumpHeld: true, ActionHeld: true });
        foreach (var pose in Enum.GetValues<PoseKind>())
        {
            var command = Read(performance, Finger(1, cloth), Finger(3 + (int)pose, TouchLayout.PoseButton(pose), started: true));
            performance.Step(command, TestTools.Step);

            Assert.Equal(pose, performance.Station!.Pose);
            performance.Run(new AthleteCommand(default), 0.1f);
        }
    }

    [Theory]
    [InlineData(Discipline.Forest)]
    [InlineData(Discipline.Rocky)]
    [InlineData(Discipline.Urban)]
    public void A_whole_event_can_be_played_with_fingers_only(Discipline discipline)
    {
        // The CPU decides, but may only act through a finger on the screen for each thing it wants.
        var performance = new Performance(RulesCatalog.For(discipline), 5, new Core.Events.EventBus());
        var cpu = new Core.Controllers.CpuController(Core.Controllers.CpuProfile.FromSkill(0.9f), new Random(6));
        var down = new System.Collections.Generic.Dictionary<string, int>();
        var next = 0;
        while (performance.Phase != PerformancePhase.Over)
        {
            var phase = performance.Phase;
            var wish = cpu.GetCommand(performance, TestTools.Step);
            var fingers = new System.Collections.Generic.List<TouchPoint>();
            void Touch(string name, bool wanted, Vector2 position, bool again = false)
            {
                var isNew = wanted && (again || !down.ContainsKey(name));
                if (!wanted)
                {
                    down.Remove(name);
                    return;
                }

                down[name] = isNew ? ++next : down[name];
                fingers.Add(new TouchPoint(down[name], isNew, position));
            }

            var move = new Vector2(wish.Move.X, wish.Move.Y);
            if (phase == PerformancePhase.Ironing)
            {
                var iron = IroningView.ClothToScreen(performance.Station!.Iron) - TouchLayout.IronOffset;
                Touch("cloth", wish.ActionHeld, Vector2.Clamp(iron + move * 60f, new Vector2(660f, 200f), new Vector2(1270f, 700f)));
                Touch("steam", wish.JumpHeld, TouchLayout.Steam);
                var pose = wish.Move.Y < -0.5f ? PoseKind.Flamingo : wish.Move.Y > 0.5f ? PoseKind.Bow : PoseKind.OneArm;
                Touch("pose", wish.TrickPressed, TouchLayout.PoseButton(pose), again: true);
                Touch("finish", wish.FinishPressed, TouchLayout.Finish.Center.ToVector2());
            }
            else if (phase == PerformancePhase.Setup)
            {
                Touch("left", wish.Move.X < 0f, TouchLayout.PushLeft);
                Touch("right", wish.Move.X > 0f, TouchLayout.PushRight);
            }
            else
            {
                Touch("stick", true, down.ContainsKey("stick") ? Thumb + move * 60f : Thumb);
                Touch("jump", wish.JumpHeld || wish.JumpPressed, TouchLayout.Jump, wish.JumpPressed);
                Touch("trick", wish.TrickPressed, TouchLayout.Trick, again: true);
                Touch("set up", wish.ActionPressed, TouchLayout.SetUp, again: true);
            }

            performance.Step(_fingers.Read(fingers, performance), TestTools.Step);
        }

        Assert.NotNull(performance.Result!.Station);
        Assert.True(performance.Result.Score.Total > 60f, $"{performance.Result}");
        Assert.True(performance.Result.Tricks > 0 && performance.Result.Poses > 0, $"{performance.Result}");
    }

    [Fact]
    public void Every_control_is_where_it_is_drawn_and_the_corner_only_pauses()
    {
        void Check(TouchControl expected, Vector2 point, PerformancePhase phase) =>
            Assert.Equal(expected, TouchLayout.ControlAt(point, phase, atStation: true));

        Check(TouchControl.Jump, TouchLayout.Jump, PerformancePhase.Approach);
        Check(TouchControl.Jump, new Vector2(1420f, 620f), PerformancePhase.Approach);
        Check(TouchControl.Trick, TouchLayout.Trick, PerformancePhase.Approach);
        Check(TouchControl.SetUp, TouchLayout.SetUp, PerformancePhase.Approach);
        Check(TouchControl.Steam, TouchLayout.Steam, PerformancePhase.Ironing);
        Check(TouchControl.Finish, TouchLayout.Finish.Center.ToVector2(), PerformancePhase.Ironing);
        Check(TouchControl.Flamingo, TouchLayout.PoseButton(PoseKind.Flamingo), PerformancePhase.Ironing);
        Assert.True(TouchLayout.IsOnPause(TouchLayout.Pause));
        Assert.All(Enum.GetValues<PerformancePhase>(), phase => Assert.Null(TouchLayout.ControlAt(TouchLayout.Pause, phase, atStation: true)));
    }

    [Fact]
    public void The_whole_cloth_can_be_reached()
    {
        foreach (var corner in new[] { NVector2.Zero, new NVector2(Cloth.Width, Cloth.Height) })
        {
            var finger = IroningView.ClothToScreen(corner) - TouchLayout.IronOffset;
            Assert.InRange(finger.Y, 0f, GameInfo.VirtualHeight - 60f);
            Assert.Equal(TouchControl.Cloth, TouchLayout.ControlAt(finger, PerformancePhase.Ironing, atStation: true));
        }
    }
}

public class TouchMenuButtonTests
{
    /// <summary>The widest menus (the briefing) go from here to 1280 minus here.</summary>
    private const float RowsStart = 210f;

    [Theory]
    [InlineData(0f, -60f, MenuButton.Up)]
    [InlineData(20f, 60f, MenuButton.Down)]
    [InlineData(-90f, 10f, MenuButton.Left)]
    [InlineData(40f, -30f, MenuButton.Right)]
    public void The_side_of_the_pad_gives_the_direction(float x, float y, MenuButton expected) =>
        Assert.Equal(expected, TouchLayout.MenuButtonAt(TouchLayout.MenuPad + new Vector2(x, y)));

    [Fact]
    public void The_middle_of_the_pad_and_the_rows_are_not_buttons()
    {
        Assert.Null(TouchLayout.MenuButtonAt(TouchLayout.MenuPad));
        for (var y = 0f; y < 720f; y += 4f)
        {
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(RowsStart, y)));
            Assert.Null(TouchLayout.MenuButtonAt(new Vector2(1280f - RowsStart, y)));
        }
    }

    [Fact]
    public void A_button_counts_once_per_press()
    {
        Assert.Equal(MenuButton.Confirm, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuConfirm) }));
        Assert.Equal(MenuButton.Back, TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, true, TouchLayout.MenuBack) }));
        Assert.Null(TouchLayout.PressedMenuButton(new[] { new TouchPoint(1, false, TouchLayout.MenuConfirm) }));
    }

    [Fact]
    public void Lowered_buttons_are_pressed_where_they_are_drawn()
    {
        var lowered = new[] { new TouchPoint(1, true, TouchLayout.MenuPad + new Vector2(0f, 60f + TouchLayout.LowMenuShift)) };

        Assert.Equal(MenuButton.Down, TouchLayout.PressedMenuButton(lowered, TouchLayout.LowMenuShift));
        Assert.True(TouchLayout.MenuPad.Y + TouchLayout.LowMenuShift + TouchLayout.MenuPadRadius <= 720f);
        Assert.True(TouchLayout.MenuConfirm.Y + TouchLayout.LowMenuShift + TouchLayout.MenuConfirmRadius <= 720f);
    }
}
