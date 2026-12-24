using System;
using System.Numerics;
using ExtremeIroningChampionship.Core.Events;

namespace ExtremeIroningChampionship.Core;

/// <summary>Stages of an event.</summary>
public enum PerformancePhase
{
    /// <summary>3, 2, 1...</summary>
    Countdown,

    /// <summary>Running, jumping and climbing to a station.</summary>
    Approach,

    /// <summary>Balancing the board.</summary>
    Setup,

    /// <summary>Ironing.</summary>
    Ironing,

    /// <summary>The judges are voting.</summary>
    Over,
}

/// <summary>Everything the result screen shows about a finished event.</summary>
/// <param name="Score">Scores of the judges.</param>
/// <param name="Station">Chosen station, or null if the time ran out before.</param>
/// <param name="Seconds">Time on the clock, penalties included.</param>
/// <param name="Falls">Falls off the course.</param>
/// <param name="Tricks">Tricks landed.</param>
/// <param name="Poses">Poses held.</param>
/// <param name="Smoothness">Smoothness of the garment, from 0 to 1.</param>
/// <param name="BurnedShare">Share of the garment that is burned, from 0 to 1.</param>
public sealed record PerformanceResult(
    ScoreCard Score,
    StationRisk? Station,
    float Seconds,
    int Falls,
    int Tricks,
    int Poses,
    float Smoothness,
    float BurnedShare);

/// <summary>What controllers may see of an event. Read-only, so a controller can only act through commands.</summary>
public interface IPerformanceView
{
    /// <summary>Rules of the event.</summary>
    EventRules Rules { get; }

    /// <summary>The course.</summary>
    Course Course { get; }

    /// <summary>The athlete.</summary>
    Athlete Athlete { get; }

    /// <summary>Current phase.</summary>
    PerformancePhase Phase { get; }

    /// <summary>Seconds since the scene started: moves platforms, rocks and wind. Penalties are not included.</summary>
    float WorldTime { get; }

    /// <summary>Tricks and poses shown so far.</summary>
    StyleJudge Judge { get; }

    /// <summary>The board being set up, or null.</summary>
    BoardSetup? Setup { get; }

    /// <summary>The ironing in progress, or null.</summary>
    IroningStation? Station { get; }
}

/// <summary>
/// One event from the countdown to the score: the heart of the game. It receives one command
/// per step, moves everything, and announces what happened on the event bus.
/// </summary>
public sealed class Performance : IPerformanceView
{
    /// <summary>Length of the countdown.</summary>
    public const float CountdownSeconds = 3f;

    /// <summary>Seconds added to the clock by a fall.</summary>
    public const float FallPenaltySeconds = 3f;

    /// <summary>Seconds a trick takes.</summary>
    public const float TrickSeconds = 0.42f;

    private const float GroundResponse = 14f;
    private const float AirResponse = 7f;
    private const float CoyoteSeconds = 0.1f;
    private const float JumpBufferSeconds = 0.12f;
    private const float JumpCutFactor = 0.45f;
    private const float FallDistance = 380f;
    private const float StaminaRecoveryPerSecond = 0.9f;
    private const float DazeSeconds = 0.45f;
    private const float RockImmunitySeconds = 1.2f;
    private const float RegrabSeconds = 0.25f;

    private readonly IEventBus _events;
    private readonly Random _random;
    private readonly Course _course;
    private int _lastPlatform;
    private float _countdown = CountdownSeconds;
    private float _coyote;
    private float _jumpBuffer;
    private float _regrab;
    private float _rockImmunity;
    private float _penalties;
    private bool _jumping;
    private StationRisk? _chosen;

    /// <summary>Prepares an event.</summary>
    /// <param name="rules">Rules.</param>
    /// <param name="seed">Seed of the course, the garment and the jolts.</param>
    /// <param name="events">Where to announce what happens.</param>
    public Performance(EventRules rules, int seed, IEventBus events)
    {
        Rules = rules;
        _events = events;
        _course = CourseGenerator.Generate(rules, seed);

        // A separate stream, so changing the course generator does not change the garment.
        _random = new Random(seed ^ 0x5EED);
        Athlete = new Athlete { Position = new Vector2(0f, 0f), StandingOn = 0 };
    }

    /// <inheritdoc />
    public EventRules Rules { get; }

    /// <inheritdoc />
    public Course Course => _course;

    /// <inheritdoc />
    public Athlete Athlete { get; }

    /// <inheritdoc />
    public PerformancePhase Phase { get; private set; } = PerformancePhase.Countdown;

    /// <inheritdoc />
    public float WorldTime { get; private set; }

    /// <inheritdoc />
    public StyleJudge Judge { get; } = new();

    /// <inheritdoc />
    public BoardSetup? Setup { get; private set; }

    /// <inheritdoc />
    public IroningStation? Station { get; private set; }

    /// <summary>Seconds left in the countdown.</summary>
    public float CountdownLeft => _countdown;

    /// <summary>Time on the clock, penalties included.</summary>
    public float Clock { get; private set; }

    /// <summary>Falls so far.</summary>
    public int Falls { get; private set; }

    /// <summary>Result, once the event is over.</summary>
    public PerformanceResult? Result { get; private set; }

    /// <summary>Station the athlete is standing on, or null.</summary>
    public StationRisk? StationHere => Athlete.StandingOn is { } index ? _course.Platforms[index].Station : null;

    /// <summary>Score if the event ended now, for the display and for tests.</summary>
    public ScoreCard CurrentScore => Scoring.Evaluate(Rules, _chosen, Station?.Cloth, Judge, Clock);

    /// <summary>Advances the event by one fixed step.</summary>
    /// <param name="command">What the athlete wants to do.</param>
    /// <param name="deltaSeconds">Step duration (1/60 s).</param>
    public void Step(AthleteCommand command, float deltaSeconds)
    {
        if (Phase == PerformancePhase.Over)
        {
            return;
        }

        if (Phase == PerformancePhase.Countdown)
        {
            _countdown -= deltaSeconds;
            if (_countdown <= 0f)
            {
                Phase = PerformancePhase.Approach;
                _events.Publish(new EventStarted());
            }

            return;
        }

        var previousTime = WorldTime;
        WorldTime += deltaSeconds;
        Clock = WorldTime + _penalties;

        switch (Phase)
        {
            case PerformancePhase.Approach:
                StepApproach(command, previousTime, deltaSeconds);
                break;
            case PerformancePhase.Setup:
                CarryWithPlatform(previousTime);
                StepSetup(command, deltaSeconds);
                break;
            default:
                CarryWithPlatform(previousTime);
                StepIroning(command, deltaSeconds);
                break;
        }

        if (Phase != PerformancePhase.Over && Clock >= Rules.LimitSeconds)
        {
            Finish();
        }
    }

    /// <summary>Debug only: ends the event at once with a very good or a very bad score.</summary>
    /// <param name="win">True for a winning score.</param>
    public void ForceResult(bool win)
    {
        if (Phase == PerformancePhase.Over)
        {
            return;
        }

        var score = win ? new ScoreCard(39f, 20f, 15f, 15f, 10f) : new ScoreCard(2f, 1f, 0f, 0f, 0f);
        End(new PerformanceResult(score, StationRisk.Safe, Clock, Falls, Judge.TricksLanded, Judge.PosesHeld, win ? 1f : 0.05f, 0f));
    }

    /// <summary>Moves the athlete along the course.</summary>
    private void StepApproach(AthleteCommand command, float previousTime, float dt)
    {
        var athlete = Athlete;
        _rockImmunity = MathF.Max(0f, _rockImmunity - dt);
        _regrab = MathF.Max(0f, _regrab - dt);
        _jumpBuffer = command.JumpPressed ? JumpBufferSeconds : MathF.Max(0f, _jumpBuffer - dt);

        if (athlete.Dazed > 0f)
        {
            athlete.Dazed = MathF.Max(0f, athlete.Dazed - dt);
            command = default;
            _jumpBuffer = 0f;
        }

        if (command.ActionPressed && StationHere is { } risk)
        {
            StartSetup(risk);
            return;
        }

        CarryWithPlatform(previousTime);
        CheckRocks();

        if (athlete.Climbing is { } climbing)
        {
            StepClimb(climbing, command, dt);
        }
        else
        {
            StepRunAndJump(command, previousTime, dt);
        }

        if (athlete.Position.Y > _course.Platforms[_lastPlatform].LeftAt(WorldTime).Y + FallDistance)
        {
            Fall();
        }
    }

    /// <summary>Moves the athlete by as much as the platform under the feet moved.</summary>
    private void CarryWithPlatform(float previousTime)
    {
        if (Athlete.StandingOn is { } index)
        {
            var platform = _course.Platforms[index];
            Athlete.Position += platform.LeftAt(WorldTime) - platform.LeftAt(previousTime);
        }
    }

    /// <summary>Running, jumping, tricks and landing.</summary>
    private void StepRunAndJump(AthleteCommand command, float previousTime, float dt)
    {
        var athlete = Athlete;
        var move = Math.Clamp(command.Move.X, -1f, 1f);
        if (move != 0f)
        {
            athlete.Facing = MathF.Sign(move);
        }

        if (command.Move.Y < -0.5f && _regrab <= 0f && athlete.Trick is null && FindClimbable() is { } climbable)
        {
            Grab(climbable);
            return;
        }

        var velocity = athlete.Velocity;
        var response = athlete.IsOnGround ? GroundResponse : AirResponse;
        velocity.X += (move * Athlete.RunSpeed - velocity.X) * (1f - MathF.Exp(-response * dt));

        if (athlete.IsOnGround)
        {
            _coyote = CoyoteSeconds;
            _jumping = false;
            velocity.Y = 0f;
            athlete.Stamina = MathF.Min(1f, athlete.Stamina + StaminaRecoveryPerSecond * dt);
        }
        else
        {
            _coyote = MathF.Max(0f, _coyote - dt);
            velocity.X += Weather.WindAt(WorldTime, Rules.Wind) * dt;
            velocity.Y = MathF.Min(Athlete.TerminalSpeed, velocity.Y + Athlete.Gravity * Rules.GravityScale * dt);

            // Letting go early makes a short hop. Tricks keep the full jump.
            if (_jumping && !command.JumpHeld && velocity.Y < 0f && athlete.Trick is null)
            {
                velocity.Y *= JumpCutFactor;
                _jumping = false;
            }
        }

        // "Coyote time" forgives a jump just after the edge; the buffer forgives one just before landing.
        if (_jumpBuffer > 0f && _coyote > 0f)
        {
            velocity.Y = -Athlete.JumpSpeed;
            _jumpBuffer = 0f;
            _coyote = 0f;
            _jumping = true;
            athlete.StandingOn = null;
            _events.Publish(new Jumped(athlete.Position));
        }

        athlete.Velocity = velocity;
        StepTrick(command, dt);

        var from = athlete.Position;
        athlete.Position += athlete.Velocity * dt;
        UpdateFooting(from, previousTime);
    }

    /// <summary>Starts and advances tricks. They only count when completed before landing.</summary>
    private void StepTrick(AthleteCommand command, float dt)
    {
        var athlete = Athlete;
        if (athlete.Trick is null)
        {
            if (command.TrickPressed && !athlete.IsOnGround)
            {
                athlete.Trick = command.Move.Y < -0.5f ? TrickKind.Somersault : command.Move.Y > 0.5f ? TrickKind.BoardSurf : TrickKind.BoardSpin;
                athlete.TrickElapsed = 0f;
                _events.Publish(new TrickStarted(athlete.Trick.Value));
            }

            return;
        }

        athlete.TrickElapsed += dt;
        if (athlete.TrickElapsed >= TrickSeconds)
        {
            var kind = athlete.Trick.Value;
            athlete.Trick = null;
            var points = Judge.LandTrick(kind);
            _events.Publish(new TrickLanded(kind, points, athlete.Position));
        }
    }

    /// <summary>
    /// Keeps the feet on the current platform or lands on a new one. Landing compares the feet
    /// with the surface before and after the step ("swept" test), so even the fastest fall
    /// cannot pass through a thin platform.
    /// </summary>
    private void UpdateFooting(Vector2 from, float previousTime)
    {
        var athlete = Athlete;
        if (athlete.StandingOn is { } current)
        {
            if (IsAbove(_course.Platforms[current], athlete.Position.X))
            {
                athlete.Position = athlete.Position with { Y = _course.Platforms[current].LeftAt(WorldTime).Y };
                return;
            }

            athlete.StandingOn = null;
            return;
        }

        if (athlete.Velocity.Y < 0f)
        {
            return;
        }

        for (var i = 0; i < _course.Platforms.Count; i++)
        {
            var platform = _course.Platforms[i];
            var before = platform.LeftAt(previousTime).Y;
            var now = platform.LeftAt(WorldTime).Y;
            if (from.Y > before + 0.5f || athlete.Position.Y < now || !IsAbove(platform, athlete.Position.X))
            {
                continue;
            }

            Land(i, now);
            return;
        }
    }

    /// <summary>True if an X coordinate is over a platform, with a little kindness at the edges.</summary>
    private bool IsAbove(Platform platform, float x)
    {
        var left = platform.LeftAt(WorldTime).X;
        return x >= left - Athlete.EdgeGrace && x <= left + platform.Width + Athlete.EdgeGrace;
    }

    /// <summary>Puts the feet on a platform; an unfinished trick becomes a stumble.</summary>
    private void Land(int index, float y)
    {
        var athlete = Athlete;
        var speed = athlete.Velocity.Y;
        athlete.Position = athlete.Position with { Y = y };
        athlete.Velocity = athlete.Velocity with { Y = 0f };
        athlete.StandingOn = index;
        _lastPlatform = index;
        _events.Publish(new Landed(athlete.Position, speed));

        if (athlete.Trick is not null)
        {
            athlete.Trick = null;
            athlete.Dazed = DazeSeconds;
            Judge.Stumble();
            _events.Publish(new Stumbled(athlete.Position));
        }
    }

    /// <summary>A wall, ladder or rope within reach, or null.</summary>
    private Climbable? FindClimbable()
    {
        var position = Athlete.Position;
        foreach (var climbable in _course.Climbables)
        {
            if (climbable is not null
                && MathF.Abs(position.X - climbable.X) <= Climbable.GrabHalfWidth
                && position.Y > climbable.Top + 1f
                && position.Y - Athlete.BodyHeight < climbable.Bottom)
            {
                return climbable;
            }
        }

        return null;
    }

    /// <summary>Holds on to something.</summary>
    private void Grab(Climbable climbable)
    {
        Athlete.Climbing = climbable;
        Athlete.StandingOn = null;
        Athlete.Velocity = Vector2.Zero;
        Athlete.Position = Athlete.Position with { X = climbable.X };
        _events.Publish(new Grabbed(Athlete.Position));
    }

    /// <summary>Climbing up and down, jumping off, and arms that get tired.</summary>
    private void StepClimb(Climbable climbing, AthleteCommand command, float dt)
    {
        var athlete = Athlete;
        if (command.Move.X != 0f)
        {
            athlete.Facing = MathF.Sign(command.Move.X);
        }

        if (_jumpBuffer > 0f)
        {
            LetGo();
            _jumpBuffer = 0f;
            _jumping = true;
            athlete.Velocity = new Vector2(MathF.Sign(command.Move.X) * Athlete.RunSpeed, -Athlete.JumpSpeed * 0.85f);
            _events.Publish(new Jumped(athlete.Position));
            return;
        }

        var direction = Math.Clamp(command.Move.Y, -1f, 1f);

        // Hanging still tires half as much as climbing, so waiting for a rock is a real option.
        var effort = MathF.Abs(direction) > 0.1f ? 1f : 0.5f;
        athlete.Stamina -= effort * dt / Rules.StaminaSeconds;
        if (athlete.Stamina <= 0f)
        {
            athlete.Stamina = 0f;
            LetGo();
            _regrab = 1f;
            _events.Publish(new Exhausted(athlete.Position));
            return;
        }

        var y = athlete.Position.Y + direction * Athlete.ClimbSpeed * dt;
        if (y <= climbing.Top)
        {
            if (climbing.IsRope)
            {
                y = climbing.Top;
            }
            else
            {
                // The top of a wall is always the edge of the next platform.
                LetGo();
                var next = IndexAfter(climbing);
                athlete.Position = new Vector2(athlete.Position.X, y);
                Land(next, _course.Platforms[next].LeftAt(WorldTime).Y);
                return;
            }
        }

        // Only on the way down: a floating platform may be a little below the end of the ladder.
        if (y > climbing.Bottom && direction > 0f)
        {
            LetGo();
            return;
        }

        athlete.Position = athlete.Position with { Y = y };
    }

    /// <summary>Platform reached by climbing something.</summary>
    private int IndexAfter(Climbable climbable)
    {
        for (var i = 0; i < _course.Climbables.Count; i++)
        {
            if (ReferenceEquals(_course.Climbables[i], climbable))
            {
                return i + 1;
            }
        }

        throw new InvalidOperationException("The climbable is not part of the course.");
    }

    /// <summary>Releases the hands; they cannot grab again for a moment.</summary>
    private void LetGo()
    {
        Athlete.Climbing = null;
        _coyote = 0f;
        _regrab = RegrabSeconds;
    }

    /// <summary>Knocks the athlete down if a rock touches the body.</summary>
    private void CheckRocks()
    {
        if (_rockImmunity > 0f)
        {
            return;
        }

        var athlete = Athlete;
        foreach (var climbable in _course.Climbables)
        {
            if (climbable?.RockAt(WorldTime) is not { } rockY
                || MathF.Abs(climbable.X - athlete.Position.X) > Climbable.RockRadius + Athlete.HalfWidth
                || rockY < athlete.Position.Y - Athlete.BodyHeight - Climbable.RockRadius
                || rockY > athlete.Position.Y + Climbable.RockRadius)
            {
                continue;
            }

            if (athlete.Climbing is not null)
            {
                LetGo();
                athlete.Velocity = Vector2.Zero;
            }

            athlete.Trick = null;
            athlete.Dazed = DazeSeconds;
            _rockImmunity = RockImmunitySeconds;
            _events.Publish(new HitByRock(athlete.Position));
            return;
        }
    }

    /// <summary>Returns to the middle of the last platform; the clock pays for it.</summary>
    private void Fall()
    {
        var position = Athlete.Position;
        Falls++;
        _penalties += FallPenaltySeconds;
        Clock += FallPenaltySeconds;
        Athlete.Position = _course.Platforms[_lastPlatform].CenterAt(WorldTime);
        Athlete.Velocity = Vector2.Zero;
        Athlete.StandingOn = _lastPlatform;
        Athlete.Climbing = null;
        Athlete.Trick = null;
        Athlete.Stamina = 1f;
        _events.Publish(new Fell(position, FallPenaltySeconds));
    }

    /// <summary>Commits to a station.</summary>
    private void StartSetup(StationRisk risk)
    {
        _chosen = risk;
        Athlete.Velocity = Vector2.Zero;
        Athlete.Facing = 1;
        Setup = new BoardSetup(WobbleAt(risk), _random);
        Phase = PerformancePhase.Setup;
        _events.Publish(new SetupStarted(risk));
    }

    /// <summary>Riskier stations shake more.</summary>
    private float WobbleAt(StationRisk risk) => Rules.Wobble * risk switch
    {
        StationRisk.Safe => 0.7f,
        StationRisk.Risky => 1f,
        _ => 1.35f,
    };

    /// <summary>Balances the board.</summary>
    private void StepSetup(AthleteCommand command, float dt)
    {
        if (Setup!.Step(command.Move.X, dt))
        {
            _events.Publish(new BoardFell());
        }

        if (!Setup.IsDone)
        {
            return;
        }

        var risk = _chosen!.Value;
        var cloth = new Cloth(GarmentTraits.Of(Rules.Garment), Rules.HeatScale, _random);
        var jolts = Rules.JoltInterval / (risk switch { StationRisk.Safe => 0.8f, StationRisk.Risky => 1f, _ => 1.2f });
        Station = new IroningStation(cloth, WobbleAt(risk), Setup.Stability, jolts, _random);
        Phase = PerformancePhase.Ironing;
        _events.Publish(new IroningStarted(Setup.Stability));
    }

    /// <summary>Irons, and passes what happened to the judges and the event bus.</summary>
    private void StepIroning(AthleteCommand command, float dt)
    {
        var step = Station!.Step(command, dt);
        if (step.CellsBurned > 0)
        {
            _events.Publish(new ClothBurned(step.CellsBurned));
        }

        if (step.JoltWarning)
        {
            _events.Publish(new JoltAnnounced());
        }

        if (step.JoltHit || step.JoltDodged)
        {
            if (step.JoltDodged)
            {
                Judge.Dodge();
            }

            _events.Publish(new Jolted(step.JoltDodged));
        }

        if (step.PoseCompleted is { } pose)
        {
            _events.Publish(new PoseHeld(pose, Judge.HoldPose(pose)));
        }

        if (command.FinishPressed)
        {
            Finish();
        }
    }

    /// <summary>Calls the judges.</summary>
    private void Finish()
    {
        var cloth = Station?.Cloth;
        End(new PerformanceResult(
            CurrentScore,
            _chosen,
            MathF.Min(Clock, Rules.LimitSeconds),
            Falls,
            Judge.TricksLanded,
            Judge.PosesHeld,
            cloth?.Smoothness ?? 0f,
            cloth?.BurnedShare ?? 0f));
    }

    /// <summary>Stores and announces the result.</summary>
    private void End(PerformanceResult result)
    {
        Result = result;
        Phase = PerformancePhase.Over;
        _events.Publish(new PerformanceOver(result));
    }
}
