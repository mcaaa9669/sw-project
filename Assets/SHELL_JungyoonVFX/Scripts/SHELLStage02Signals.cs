using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

internal static class SHELLStage02Signals
{
    private static readonly Color Violet = new(0.72f, 0.42f, 1f);
    private static readonly Color Teal = new(0.32f, 0.91f, 0.86f);
    private static readonly Color Gold = new(1f, 0.74f, 0.36f);
    private static GameObject tracePrefab;

    internal readonly struct Connection
    {
        internal readonly Component Target;
        internal readonly Vector3 State;

        internal Connection(Component target, Vector3 state)
        {
            Target = target;
            State = state;
        }
    }

    internal static List<Connection> Capture(Component source, UnityEvent signal)
    {
        if (source is Lever || !SHELLStage02Feedback.AppliesTo(source))
            return null;

        List<Connection> connections = null;
        for (int i = 0; i < signal.GetPersistentEventCount(); i++)
        {
            if (signal.GetPersistentListenerState(i) == UnityEventCallState.Off ||
                signal.GetPersistentTarget(i) is not Component target || target == null ||
                target.gameObject.scene != source.gameObject.scene ||
                !IsDeviceCommand(target, signal.GetPersistentMethodName(i)))
                continue;

            connections ??= new List<Connection>();
            if (!connections.Exists(connection => connection.Target == target))
                connections.Add(new Connection(target, StateOf(target)));
        }
        return connections;
    }

    private static bool IsDeviceCommand(Component target, string method) => target switch
    {
        SinkingWall wall => !wall.SuppressFeedback &&
            (method is nameof(SinkingWall.Sink) or nameof(SinkingWall.Rise) or nameof(SinkingWall.RetractUp)),
        PoisonLower => false, // No extra signal trail for drainage.
        RockPlatform => method is nameof(RockPlatform.BeginPressure) or nameof(RockPlatform.EndPressure),
        MovingPlatform platform => !platform.SuppressMotionVisualEffects &&
            (method is nameof(MovingPlatform.StartMoving) or nameof(MovingPlatform.StopMoving)),
        LaserSignal => method is nameof(LaserSignal.StartDevices) or nameof(LaserSignal.StopDevices),
        _ => false
    };

    private static Vector3 StateOf(Component target)
    {
        if (target is SinkingWall wall)
            return wall.FeedbackTarget;

        float state = target switch
        {
            PoisonLower drain => drain.FeedbackLowering ? 1f : 0f,
            RockPlatform rock => rock.FeedbackPressureHeld ? 1f : 0f,
            MovingPlatform platform => platform.FeedbackMoving ? 1f : 0f,
            LaserSignal laser => (int)laser.CurrentState,
            _ => 0f
        };
        return Vector3.right * state;
    }

    internal static void PlayChanges(Component source, SpriteRenderer plate, List<Connection> connections)
    {
        if (source == null || connections == null)
            return;

        Vector3 origin = plate != null ? plate.bounds.center : source.transform.position;
        foreach (Connection connection in connections)
        {
            Component target = connection.Target;
            if (target == null || StateOf(target) == connection.State)
                continue;

            if (target is LaserSignal laser)
                FollowLaserNetwork(source, origin, laser);
            else
                Launch(source, origin, Socket(target), target, target is PoisonLower ? Teal : Violet, Gold, false);
        }
    }

    private static void FollowLaserNetwork(Component source, Vector3 origin, LaserSignal signal)
    {
        foreach (LaserSensor sensor in Object.FindObjectsByType<LaserSensor>(FindObjectsSortMode.None))
        {
            if (sensor.FeedbackSignal == signal && sensor.gameObject.scene == source.gameObject.scene)
                Launch(source, origin, sensor.LensPosition, sensor, Teal, Gold, false);
        }
    }

    internal static Vector3 Socket(Component target) => target switch
    {
        LaserSensor sensor => sensor.LensPosition,
        MovingPlatform platform => platform.FeedbackCenter,
        RockPlatform rock when rock.TryGetComponent(out MovingPlatform platform) => platform.FeedbackCenter,
        SinkingWall wall => wall.ClosedPosition,
        PoisonLower drain => drain.SurfaceCenter,
        _ => target.transform.position
    };

    internal static void PlayBeam(LaserSensor sensor, Vector2 contact, LaserSignal.State selection)
    {
        if (!SHELLStage02Feedback.AppliesTo(sensor) || !sensor.TryGetBeamEnds(out Vector3 first, out Vector3 last))
            return;

        Color beamColor = selection == LaserSignal.State.Laser0 ? Gold : Teal;
        Vector3 lens = sensor.LensPosition;
        Vector3 projected = new(contact.x, contact.y, sensor.transform.position.z);
        Vector3 axis = (last - first).normalized;
        projected = first + axis * Mathf.Clamp(Vector3.Dot(projected - first, axis), 0f, Vector3.Distance(first, last));
        Vector3 farEnd = (lens - first).sqrMagnitude < (lens - last).sqrMagnitude ? last : first;
        SHELLStage02Feedback.Burst(sensor, "SignalArrival", lens, 0.36f, beamColor);
        // Start on the collider axis; both the travel and the residual arc stay on the beam.
        Vector3 nearEnd = farEnd == last ? first : last;
        Vector3 start = nearEnd + (projected - nearEnd) * 0.25f;
        Launch(sensor, start, farEnd, null, beamColor, Color.white, true);
    }

    private static void Launch(Component owner, Vector3 origin, Vector3 destination, Component anchor,
        Color primary, Color secondary, bool beam)
    {
        if (tracePrefab == null)
            tracePrefab = Resources.Load<GameObject>("SHELL_JungyoonVFX/FX_Stage02EnergyTrace");
        if (tracePrefab == null || !tracePrefab.activeSelf ||
            !tracePrefab.TryGetComponent<SHELLStage02EnergyTrace>(out _))
            return;

        GameObject effect = Object.Instantiate(tracePrefab, origin, Quaternion.identity);
        if (effect.scene != owner.gameObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(effect, owner.gameObject.scene);
        effect.GetComponent<SHELLStage02EnergyTrace>().Begin(origin, destination, anchor, primary, secondary, beam);
    }
}
