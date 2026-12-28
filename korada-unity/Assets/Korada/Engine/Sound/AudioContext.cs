// The Web Audio API in plain C#: as much of it as the game uses, with the same names, the same behaviour and, up to rounding, the same samples as in the browser.
// Two threads: the game thread makes nodes and connects them, the audio thread calls Render. Whatever the game thread wants to change is written into a list of commands,
// which the audio thread reads before each block of 128 frames; neither ever waits for the other for longer than it takes to add one entry to a list.
using System;
using System.Collections.Generic;
using System.Threading;

namespace Korada.Sound
{
    public sealed class AudioContext
    {
        public const int Block = 128; // frames that are made at a time, as in every browser
        public static double defaultSampleRate = 48000; // for `new AudioContext()`: the host sets it to the rate of its output

        public AudioContext() : this(defaultSampleRate) { }
        public AudioContext(double sampleRate) { this.sampleRate = sampleRate; for (int i = 0; i < work.Length; i++) work[i] = new float[Block]; while (free < 128) pool[free++] = new float[Block]; destination = new AudioDestinationNode(this); }

        public double sampleRate { get; }
        public double currentTime => Seen / sampleRate; // seconds; the start of the next block that will be made
        public string state { get; private set; } = "running"; // or "suspended", "closed"
        public AudioDestinationNode destination { get; }
        public Exception error { get; private set; } // the last thing that went wrong inside or in a callback, for the log; the sound goes on
        internal void Wrong(Exception e) => error = e;

        public void suspend() { if (state == "running") { state = "suspended"; still = true; } } // time stands still, Render gives silence
        public void resume() { if (state == "suspended") { state = "running"; still = false; alone = 0; } }
        public void close() { state = "closed"; still = closed = true; }

        public GainNode createGain() => new GainNode(this);
        public BiquadFilterNode createBiquadFilter() => new BiquadFilterNode(this);
        public StereoPannerNode createStereoPanner() => new StereoPannerNode(this);
        public ConvolverNode createConvolver() => new ConvolverNode(this);
        public DynamicsCompressorNode createDynamicsCompressor() => new DynamicsCompressorNode(this);
        public AudioBufferSourceNode createBufferSource() => new AudioBufferSourceNode(this);
        public AudioBuffer createBuffer(double numberOfChannels, double length, double sampleRate) => new AudioBuffer((int)numberOfChannels, (int)length, sampleRate);

        // ---- unpacking of clips, on a thread of its own that lives as long as there is something to do
        sealed class Job { public SoundClip clip; public Action<AudioBuffer> ok; public Action fail; public AudioBuffer result; }
        readonly Queue<Job> jobs = new Queue<Job>(), ready = new Queue<Job>(); bool working; // all three guarded by jobs

        public AudioBuffer decode(SoundClip clip) => new AudioBuffer(Resampler.Convert(clip.unpack(), clip.sampleRate, sampleRate), sampleRate).Clean(); // at once
        public void decodeAudioData(SoundClip clip, Action<AudioBuffer> ok, Action fail = null) // the answer comes with one of the next calls of Pump, in the order of the questions
        {
            lock (jobs) { jobs.Enqueue(new Job { clip = clip, ok = ok, fail = fail }); if (working) return; working = true; }
            new Thread(Unpack) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Korada.Sound" }.Start();
        }
        void Unpack()
        {
            while (true)
            {
                Job j; lock (jobs) { if (jobs.Count == 0 || closed) { working = false; return; } j = jobs.Dequeue(); }
                try { j.result = decode(j.clip); } catch (Exception e) { error = e; }
                lock (jobs) ready.Enqueue(j);
            }
        }

        // ---- game thread, once per frame: calls back for clips that were unpacked and sounds that have ended
        public void Pump()
        {
            int now = Environment.TickCount, dt = Math.Min(Math.Abs(unchecked(now - pumped)), 100); pumped = now; if (calls != known) { known = calls; alone = 0; } else if ((alone += dt) > 1000) Alone(dt);
            while (true) { Job j; lock (jobs) { if (ready.Count == 0) break; j = ready.Dequeue(); } try { if (j.result != null) j.ok?.Invoke(j.result); else j.fail?.Invoke(); } catch (Exception e) { error = e; } }
            AudioBufferSourceNode list = Interlocked.Exchange(ref ended, null), s = null; while (list != null) { var n = list.ended; list.ended = s; s = list; list = n; } // the newest came first: turn it round
            while (s != null) { var n = s.ended; s.ended = null; try { s.onended?.Invoke(); } catch (Exception e) { error = e; } s = n; }
        }
        int pumped = Environment.TickCount, known, alone; volatile int calls; // calls of Render, and milliseconds without one

        void Alone(int ms) // nobody asks for sound, because there is no device or it is being changed: time goes on all the same, so that sounds end and commands do not pile up
        {
            if (!Monitor.TryEnter(render)) return;
            try { Listen(); if (still) return; owed += ms * sampleRate / 1000 / Block; int n = (int)owed; owed -= n; Pass(n); Settle(); } catch (Exception e) { error = e; } finally { Monitor.Exit(render); }
        }
        double owed;

        // ---- commands, from any thread to the audio thread
        readonly object gate = new object(); AudioCommand[] box = new AudioCommand[1024], read = new AudioCommand[1024]; volatile int sent;
        internal void Send(AudioPart who, int what, object with, double x = 0, double y = 0, double z = 0)
        {
            lock (gate) { if (closed) return; if (sent == box.Length) Array.Resize(ref box, sent * 2); ref var c = ref box[sent]; c.who = who; c.what = what; c.with = with; c.x = x; c.y = y; c.z = z; sent++; }
        }
        void Listen()
        {
            if (sent == 0 || !Monitor.TryEnter(gate)) return; int n; AudioCommand[] b; try { n = sent; b = box; box = read; read = b; sent = 0; } finally { Monitor.Exit(gate); }
            for (int i = 0; i < n; i++) try { b[i].who.Do(ref b[i]); } catch (Exception e) { error = e; } Array.Clear(b, 0, n);
        }

        // ---- audio thread
        internal long frame; long clock; volatile bool still, closed; // first frame of the block that is being made, and the same for everybody else
        internal long Seen => Interlocked.Read(ref clock);
        internal readonly float[][] work = new float[4][]; internal readonly float[] one = new float[1]; internal readonly BiquadFilterNode.Form[] form = new BiquadFilterNode.Form[Block]; internal int rooms; // room for moving parameters and filters; number of reverbs
        readonly float[][] pool = new float[512][]; int free; // blocks nobody uses
        internal float[] Take() => free > 0 ? pool[--free] : new float[Block];
        internal void Give(float[] a) { if (free < pool.Length) pool[free++] = a; }

        internal AudioNode sleepers; AudioBufferSourceNode playing, ended; // nodes that fell silent in this block; sources that have been started; those that are over and wait for Pump
        internal void Join(AudioBufferSourceNode s) { s.after = playing; if (playing != null) playing.before = s; playing = s; }
        internal void Leave(AudioBufferSourceNode s)
        {
            if (s.after != null) s.after.before = s.before; if (s.before != null) s.before.after = s.after; else playing = s.after; s.before = s.after = null;
            AudioBufferSourceNode head; do { head = ended; s.ended = head; } while (Interlocked.CompareExchange(ref ended, s, head) != head);
        }

        readonly object render = new object(); readonly float[] left = new float[Block], right = new float[Block]; int rest; // the last block, and how much of it has not been handed out

        // Fills `interleaved` with the next frames, whatever their number. Called by the audio thread of the host; makes no garbage and never throws
        public void Render(float[] interleaved, int channels)
        {
            if (interleaved == null || channels < 1) return; calls++;
            if (!Monitor.TryEnter(render)) { Array.Clear(interleaved, 0, interleaved.Length); return; }
            try
            {
                int frames = interleaved.Length / channels, i = 0; if (frames * channels < interleaved.Length) Array.Clear(interleaved, frames * channels, interleaved.Length - frames * channels);
                while (i < frames)
                {
                    if (rest == 0) { Make(); rest = Block; }
                    int n = Math.Min(rest, frames - i), k = Block - rest, o = i * channels; rest -= n; i += n;
                    if (channels == 2) for (; n > 0; n--, k++, o += 2) { interleaved[o] = left[k]; interleaved[o + 1] = right[k]; }
                    else if (channels == 1) for (; n > 0; n--, k++, o++) interleaved[o] = 0.5f * (left[k] + right[k]);
                    else for (; n > 0; n--, k++, o += channels) { interleaved[o] = left[k]; interleaved[o + 1] = right[k]; for (int c = 2; c < channels; c++) interleaved[o + c] = 0; }
                }
            }
            finally { Monitor.Exit(render); }
        }

        void Make() // the next block
        {
            bool sound = false;
            try
            {
                Listen();
                if (!still)
                {
                    var d = destination; d.Pull();
                    if (d.ch > 0) { sound = true; Copy(d.l, left); Copy(d.ch == 2 ? d.r : d.l, right); d.Drop(); }
                    Settle(); Pass(1);
                }
            }
            catch (Exception e) { error = e; sound = false; }
            if (!sound) { Array.Clear(left, 0, Block); Array.Clear(right, 0, Block); }
        }
        static void Copy(float[] a, float[] b) { for (int i = 0; i < a.Length && i < b.Length; i++) { float x = a[i]; b[i] = x > -1e9f && x < 1e9f ? x : 0; } } // no broken number ever leaves

        void Settle() // after a block: sources nobody listens to end in time, silent nodes leave
        {
            for (var s = playing; s != null;) { var n = s.after; s.Unheard(); s = n; }
            while (sleepers != null) { var s = sleepers; sleepers = s.sleeper; s.sleeper = null; s.Sleep(); }
        }
        void Pass(int blocks) { frame += (long)blocks * Block; Interlocked.Exchange(ref clock, frame); }
    }
}
