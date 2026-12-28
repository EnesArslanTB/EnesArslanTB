// The sound files of the game, Resources/ses/*.bytes: a directory of names followed by the clips. A clip stays packed until it is asked for.
// Layout, little endian: "KSES", u16 version, u16 names; for each name: text, u8 clips, and for each clip u32 offset, u32 bytes, u32 samples; u8 loops, each text and f64 seconds; then the
// clips. A text is u8 length and UTF-8. All clips are MPEG-1 Layer III with one channel.
using System;
using System.Text;

namespace Korada.Sound
{
    public sealed class SoundClip // one sound, still packed
    {
        public readonly string name; public readonly int length; public readonly double sampleRate; // samples and samples per second
        readonly byte[] data; readonly int at, size;
        internal SoundClip(string name, byte[] data, int at, int size, int length) { this.name = name; this.data = data; this.at = at; this.size = size; this.length = length; sampleRate = new[] { 44100, 48000, 32000, 32000 }[data[at + 2] >> 2 & 3]; }
        public double duration => length / sampleRate;
        public SoundClip buffer => this; // the web version hands over the bytes behind an array, clip.buffer; here it is the clip itself
        public float[] unpack() => Layer3.Decode(data, at, size, length); // the samples at the clip's own rate
    }

    public sealed class SoundPack
    {
        public readonly Dict<SoundClip[]> clips = new Dict<SoundClip[]>(); // name -> its variants
        public readonly Dict<double> loops = new Dict<double>(); // name -> seconds after which the sound repeats
        public SoundPack head => this; // p.head.clips and p.get(q) of the web version keep working
        public SoundClip get(SoundClip clip) => clip;

        public static SoundPack Load(byte[] file)
        {
            var p = new SoundPack(); int i = 8; if (file == null || file.Length < 8 || Encoding.ASCII.GetString(file, 0, 4) != "KSES" || file[4] != 1) throw new FormatException("not a sound pack");
            int U32() { i += 4; return file[i - 4] | file[i - 3] << 8 | file[i - 2] << 16 | file[i - 1] << 24; }
            string Text() { int n = file[i]; i += n + 1; return Encoding.UTF8.GetString(file, i - n, n); }
            int names = file[6] | file[7] << 8; var key = new string[names]; var dir = new int[names][];
            for (int k = 0; k < names; k++) { key[k] = Text(); dir[k] = new int[file[i++] * 3]; for (int j = 0; j < dir[k].Length; j++) dir[k][j] = U32(); }
            for (int n = file[i++]; n > 0; n--) { string k = Text(); long v = (uint)U32() | (long)U32() << 32; p.loops[k] = BitConverter.Int64BitsToDouble(v); }
            for (int k = 0; k < names; k++) { var l = new SoundClip[dir[k].Length / 3]; for (int j = 0; j < l.Length; j++) l[j] = new SoundClip(key[k], file, i + dir[k][j * 3], dir[k][j * 3 + 1], dir[k][j * 3 + 2]); p.clips[key[k]] = l; }
            return p;
        }
    }
}
