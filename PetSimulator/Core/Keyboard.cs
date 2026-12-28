namespace PetSimulator.Core;

public sealed class BreakException : Exception;
public sealed class ResetException : Exception;

/// <summary>Key queue between the window and the BASIC thread, with the STOP key and requests such as "open this file".</summary>
public sealed class Keyboard
{
    readonly Queue<char> _keys = [];
    readonly Queue<Action> _requests = [];
    readonly object _gate = new();
    bool _stop, _reset;

    /// <summary>Fail instead of waiting forever when no key is queued (used by tests).</summary>
    public bool NonInteractive { get; set; }

    /// <summary>The key held down now, as PEEK(151) shows it; 255 for none.</summary>
    public volatile byte HeldKey = 255;
    public volatile bool ShiftHeld;

    public int Count { get { lock (_gate) return _keys.Count; } }

    public void Type(string petscii)
    {
        lock (_gate)
        {
            foreach (char c in petscii) _keys.Enqueue(c);
            Monitor.PulseAll(_gate);
        }
    }

    public void Truncate(int count)
    {
        lock (_gate)
        {
            if (count == 0) _keys.Clear();
        }
    }

    public void Stop() { lock (_gate) { _stop = true; Monitor.PulseAll(_gate); } }

    public void Reset() { lock (_gate) { _reset = true; _keys.Clear(); _requests.Clear(); Monitor.PulseAll(_gate); } }

    /// <summary>Runs an action on the BASIC thread as soon as it is back at READY.</summary>
    public void Request(Action action) { lock (_gate) { _requests.Enqueue(action); Monitor.PulseAll(_gate); } }

    /// <summary>Throws if STOP or reset was pressed.</summary>
    public void Check()
    {
        if (!Volatile.Read(ref _stop) && !Volatile.Read(ref _reset)) return;
        lock (_gate)
        {
            if (_reset) { _reset = _stop = false; throw new ResetException(); }
            _stop = false;
            _keys.Clear();
            throw new BreakException();
        }
    }

    public char? TryTake()
    {
        lock (_gate) return _keys.TryDequeue(out char c) ? c : null;
    }

    /// <summary>Waits for a key. At the READY prompt it may return a request instead, and STOP does nothing.</summary>
    public (char Key, Action? Request) Wait(bool atPrompt)
    {
        lock (_gate)
        {
            for (;;)
            {
                if (atPrompt && !_reset) _stop = false;
                Check();
                if (atPrompt && _requests.TryDequeue(out var request)) return ('\0', request);
                if (_keys.TryDequeue(out char c)) return (c, null);
                if (NonInteractive) throw new InvalidOperationException("BASIC waits for a key, but none is queued.");
                Monitor.Wait(_gate);
            }
        }
    }
}
