using System;
using System.Numerics;

namespace ExtremeIroningChampionship.Core.Controllers;

/// <summary>
/// A CPU athlete. It plays with the same commands and limits as a person, and makes human
/// mistakes: jumps from the wrong place, reacts late, forgets the iron. It is used to measure
/// the difficulty of every event (see the balance tests) and as the autopilot of Debug builds.
/// </summary>
public sealed class CpuController : IAthleteController
{
    private readonly CpuProfile _profile;
    private readonly Random _random;
    private int _link = -1;
    private float _jumpOffset;
    private float _misjudge;
    private bool _wantsTrick;
    private float _trickMoment;
    private float _reaction;
    private float _push;
    private Vector2 _stroke;
    private bool _hasStroke;
    private float _pause;
    private bool _joltSeen;
    private bool _dodging;
    private float _poseDelay = 1.5f;

    /// <summary>Creates a CPU athlete.</summary>
    /// <param name="profile">How good it is.</param>
    /// <param name="random">Source of its mistakes.</param>
    public CpuController(CpuProfile profile, Random random)
    {
        _profile = profile;
        _random = random;
    }

    /// <inheritdoc />
    public AthleteCommand GetCommand(IPerformanceView view, float deltaSeconds) => view.Phase switch
    {
        PerformancePhase.Approach => Approach(view),
        PerformancePhase.Setup => Balance(view.Setup!, deltaSeconds),
        PerformancePhase.Ironing => Iron(view, view.Station!, deltaSeconds),
        _ => default,
    };

    /// <summary>Follows the route platform by platform.</summary>
    private AthleteCommand Approach(IPerformanceView view)
    {
        var athlete = view.Athlete;
        var course = view.Course;

        if (athlete.StandingOn is { } here)
        {
            if (course.Platforms[here].Station == _profile.Target)
            {
                var offset = course.Platforms[here].CenterAt(view.WorldTime).X - athlete.Position.X;
                return MathF.Abs(offset) > 30f ? Go(MathF.Sign(offset)) : new AthleteCommand(Vector2.Zero, ActionPressed: true);
            }

            if (here != _link || _jumpOffset < 0f)
            {
                // A new attempt gets a new mistake, otherwise a bad jump would repeat forever.
                _link = here;
                _jumpOffset = _random.NextSingle() * _profile.JumpError * 0.7f;
                _misjudge = (_random.NextSingle() - 0.3f) * _profile.JumpError * 0.8f;
                _wantsTrick = _random.NextSingle() < _profile.TrickChance;

                // Upward speed at which the trick starts: too late in the jump means a stumble.
                _trickMoment = -560f + _random.NextSingle() * _profile.ReactionSeconds * 1700f;
            }

            return LeavePlatform(view, here);
        }

        // Forces a new mistake after a fall back to the same platform.
        _jumpOffset = -1f;
        return athlete.Climbing is { } climbing ? Climb(view, climbing) : Fly(view);
    }

    /// <summary>Walks to the right spot of the platform and starts the next link.</summary>
    private AthleteCommand LeavePlatform(IPerformanceView view, int here)
    {
        var course = view.Course;
        var athlete = view.Athlete;
        var platform = course.Platforms[here];
        var time = view.WorldTime;

        if (course.Links[here] == LinkKind.Climb)
        {
            var climbable = course.Climbables[here]!;
            var offset = climbable.X - athlete.Position.X;
            var wait = RockIsComing(climbable, athlete.Position.Y, time) || athlete.Stamina < 0.98f;
            if (wait)
            {
                // Next to the wall, but out of the way of the rocks.
                var refuge = climbable.X - 45f - athlete.Position.X;
                return MathF.Abs(refuge) > 8f ? Go(MathF.Sign(refuge)) : default;
            }

            return MathF.Abs(offset) > 12f ? Go(MathF.Sign(offset)) : new AthleteCommand(new Vector2(0f, -1f));
        }

        var edge = platform.LeftAt(time).X + platform.Width;
        var distance = edge - _jumpOffset - athlete.Position.X;
        if (distance > 6f)
        {
            return Go(1f);
        }

        var next = course.Platforms[here + 1];
        if (view.CrackedFor(here + 1) is not null)
        {
            // It fell under us a moment ago: wait until it is back.
            return default;
        }

        if (course.Links[here] == LinkKind.Jump && (next.IsMoving || platform.IsMoving) && !CanReach(view, next, athlete.Position, _misjudge))
        {
            // The platform is too far right now: wait for it to come back, close to the edge.
            _jumpOffset = MathF.Max(0f, _jumpOffset - 2f);
            return default;
        }

        return new AthleteCommand(new Vector2(1f, 0f), JumpPressed: true, JumpHeld: true);
    }

    /// <summary>True if the athlete believes that a full jump from here lands on the platform where it will be by then.</summary>
    private static bool CanReach(IPerformanceView view, Platform next, Vector2 from, float misjudge)
    {
        var gravity = view.Rules.GravityScale;
        var arrival = view.WorldTime + 0.7f;
        var target = next.LeftAt(arrival);
        var reach = Athlete.JumpReach(from.Y - target.Y, gravity) * 0.9f + misjudge;
        return reach > 0f && target.X - from.X < reach;
    }

    /// <summary>Steers in the air: to the rope if there is one ahead, otherwise to the next platform.</summary>
    private AthleteCommand Fly(IPerformanceView view)
    {
        var athlete = view.Athlete;
        var index = Math.Clamp(_link, 0, view.Course.Links.Count - 1);
        var climbable = view.Course.Climbables[index];
        if (climbable is { IsRope: true } && athlete.Position.X < climbable.X + 10f)
        {
            return new AthleteCommand(new Vector2(1f, -1f), JumpHeld: true);
        }

        var next = view.Course.Platforms[index + 1];
        var left = next.LeftAt(view.WorldTime).X;
        var goal = left + MathF.Min(60f, next.Width / 2f);
        var direction = Math.Clamp((goal - athlete.Position.X) / 25f, -1f, 1f);

        var trick = _wantsTrick && athlete.Velocity.Y >= _trickMoment;
        if (!trick)
        {
            return new AthleteCommand(new Vector2(direction, 0f), JumpHeld: true);
        }

        _wantsTrick = false;
        var vertical = !view.Judge.HasShown(TrickKind.BoardSpin) ? 0f : !view.Judge.HasShown(TrickKind.Somersault) ? -1f
            : !view.Judge.HasShown(TrickKind.BoardSurf) ? 1f : _random.Next(3) - 1f;
        return new AthleteCommand(new Vector2(direction, vertical), JumpHeld: true, TrickPressed: true);
    }

    /// <summary>Climbs a wall to the top, or a rope until the next platform is a comfortable jump away.</summary>
    private AthleteCommand Climb(IPerformanceView view, Climbable climbing)
    {
        var up = new AthleteCommand(new Vector2(0f, -1f));
        if (!climbing.IsRope)
        {
            return up;
        }

        var next = view.Course.Platforms[Math.Clamp(_link, 0, view.Course.Links.Count - 1) + 1];
        return view.Athlete.Position.Y < next.LeftAt(view.WorldTime).Y - 15f
            ? new AthleteCommand(new Vector2(1f, 0f), JumpPressed: true, JumpHeld: true)
            : up;
    }

    /// <summary>True if starting to climb now would meet a rock on the way.</summary>
    private bool RockIsComing(Climbable climbable, float bottom, float time)
    {
        if (climbable.RockPeriod <= 0f)
        {
            return false;
        }

        // Checks the future at a few moments of the climb: possible because rocks are a function of time.
        // A slow reaction sees less of it.
        var climbSeconds = (bottom - climbable.Top) / Athlete.ClimbSpeed;
        var horizon = climbSeconds * (1f - _profile.ReactionSeconds);
        for (var t = 0f; t < horizon; t += 0.05f)
        {
            var feet = bottom - t * Athlete.ClimbSpeed;
            if (climbable.RockAt(time + t) is { } rock && rock > feet - Athlete.BodyHeight - 30f && rock < feet + 20f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Pushes against the tilt, looking at it only every now and then.</summary>
    private AthleteCommand Balance(BoardSetup setup, float dt)
    {
        _reaction -= dt;
        if (_reaction <= 0f)
        {
            _reaction = _profile.ReactionSeconds * 0.6f;
            var urgency = setup.Tilt + setup.TiltSpeed * 0.45f;
            _push = MathF.Abs(urgency) < 0.08f ? 0f : -Math.Clamp(urgency * 2.5f, -1f, 1f);
        }

        return new AthleteCommand(new Vector2(_push, 0f));
    }

    /// <summary>Goes from crease to crease, lifts before jolts, poses, and calls the judges when happy.</summary>
    private AthleteCommand Iron(IPerformanceView view, IroningStation station, float dt)
    {
        if (station.JoltCountdown is { } countdown)
        {
            if (!_joltSeen)
            {
                _joltSeen = true;
                _dodging = _random.NextSingle() < _profile.DodgeChance;
            }

            if (_dodging && IroningStation.WarningSeconds - countdown > _profile.ReactionSeconds)
            {
                return default;
            }
        }
        else
        {
            _joltSeen = false;
            _dodging = false;
        }

        if (station.Cloth.Smoothness >= _profile.TargetSmoothness)
        {
            return new AthleteCommand(Vector2.Zero, FinishPressed: true);
        }

        _pause -= dt;
        if (_pause > 0f)
        {
            return new AthleteCommand(Vector2.Zero, ActionHeld: true);
        }

        if (!_hasStroke || Vector2.Distance(station.Iron, _stroke) < 22f)
        {
            if (_hasStroke && _random.NextSingle() < _profile.StopChance)
            {
                _pause = 0.35f + 0.5f * _random.NextSingle();
            }

            _stroke = NextStroke(station);
            _hasStroke = true;
        }

        var direction = _stroke - station.Iron;
        var move = direction / MathF.Max(1f, direction.Length()) * _profile.IronPace;
        var (steam, hot) = LookUnderIron(station);

        _poseDelay -= dt;
        var pose = false;
        if (_poseDelay <= 0f && !hot && station.Pose is null)
        {
            _poseDelay = 3f + 5f * (1f - _profile.TrickChance);
            pose = _random.NextSingle() < _profile.TrickChance;
            if (pose)
            {
                move.Y = !view.Judge.HasShown(PoseKind.OneArm) ? 0f : !view.Judge.HasShown(PoseKind.Flamingo) ? -1f : 1f;
            }
        }

        return new AthleteCommand(move, JumpHeld: steam, TrickPressed: pose, ActionHeld: !hot);
    }

    /// <summary>The crease that is worth the trip: deep, close and not hot.</summary>
    private static Vector2 NextStroke(IroningStation station)
    {
        var best = station.Iron;
        var bestValue = float.MinValue;
        for (var row = 0; row < Cloth.Rows; row++)
        {
            for (var column = 0; column < Cloth.Columns; column++)
            {
                var center = new Vector2((column + 0.5f) * Cloth.CellSize, (row + 0.5f) * Cloth.CellSize);
                var distance = Vector2.Distance(center, station.Iron);
                if (distance < 60f)
                {
                    continue;
                }

                var value = station.Cloth.WrinkleAt(column, row) * 2f - station.Cloth.HeatAt(column, row) * 2f - distance / 500f;
                if (value > bestValue)
                {
                    bestValue = value;
                    best = center;
                }
            }
        }

        return best;
    }

    /// <summary>Checks the cells under the iron: is steam needed, is something about to burn?</summary>
    private (bool Steam, bool Hot) LookUnderIron(IroningStation station)
    {
        var stubborn = 0;
        var hottest = 0f;
        for (var row = 0; row < Cloth.Rows; row++)
        {
            for (var column = 0; column < Cloth.Columns; column++)
            {
                if (!Cloth.IsUnder(station.Iron, column, row))
                {
                    continue;
                }

                stubborn += station.Cloth.NeedsSteam(column, row) ? 1 : 0;
                hottest = MathF.Max(hottest, station.Cloth.HeatAt(column, row));
            }
        }

        // Late reactions notice the smoke later.
        return (stubborn > 0, hottest > 0.95f - 0.3f * _profile.IronPace + 0.35f * _profile.ReactionSeconds);
    }

    /// <summary>Just walk.</summary>
    private static AthleteCommand Go(float direction) => new(new Vector2(direction, 0f));
}
