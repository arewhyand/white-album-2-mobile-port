using System;
using System.IO;
using System.Linq;

static class GlobalProgressChecks
{
    public static void Run()
    {
        int checks = 0;
        void Check(bool condition) { checks++; if (!condition) throw new Exception("Global progress check " + checks + " failed"); }
        void Reject(Action action)
        {
            try { action(); } catch (Exception e) when (e is InvalidDataException or ArgumentOutOfRangeException) { checks++; return; }
            throw new Exception("Invalid global state accepted");
        }
        string root = Path.Combine(Path.GetTempPath(), "wa2-progress-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            string path = Path.Combine(root, "sys.sav");
            byte[] legacy = new byte[Wa2GlobalProgress.Size]; legacy[0x80001] = 9; legacy[0x240000] = 123;
            File.WriteAllBytes(path, legacy);
            var store = new Wa2GlobalProgress(path);
            Check(!store.Dirty && !store.Recovered && File.ReadAllBytes(path).SequenceEqual(legacy));
            Check(store.ReadByte(0x80001) == 9);
            store.WriteByte(0, 0x80); store.WriteInt(0x268480 + 210 * 4, 1);
            Check(store.Dirty && File.ReadAllBytes(path).SequenceEqual(legacy));
            store.Flush(); Check(!store.Dirty);
            Check(ReaderSaveStore.Payload(File.ReadAllBytes(path))[0x240000] == 123);
            Check(File.ReadAllBytes(path + ".previous").SequenceEqual(legacy));
            var loaded = new Wa2GlobalProgress(path);
            Check(loaded.ReadByte(0) == 0x80 && loaded.ReadInt(0x268480 + 210 * 4) == 1);
            loaded.WriteByte(0, 0x80); loaded.WriteInt(0x268480 + 210 * 4, 1);
            Check(!loaded.Dirty); // Re-reading a line does not schedule disk work.
            byte[] current = File.ReadAllBytes(path);
            File.WriteAllBytes(path + ".pending", new byte[33]);
            Check(new Wa2GlobalProgress(path).ReadByte(0) == 0x80);
            var corrupt = (byte[])current.Clone(); corrupt[100] ^= 1; File.WriteAllBytes(path, corrupt);
            var recovered = new Wa2GlobalProgress(path);
            Check(recovered.Recovered && recovered.ReadByte(0) == 0 && recovered.ReadByte(0x80001) == 9);
            recovered.WriteByte(1, 0x40); recovered.Flush();
            Check(File.ReadAllBytes(path + ".previous").SequenceEqual(legacy));
            Check(new Wa2GlobalProgress(path).ReadByte(1) == 0x40);
            Reject(() => loaded.ReadByte(-1)); Reject(() => loaded.WriteInt(Wa2GlobalProgress.Size - 3, 1));
            File.WriteAllBytes(path, new byte[1]); File.WriteAllBytes(path + ".previous", new byte[2]);
            Reject(() => new Wa2GlobalProgress(path));
            Check(File.ReadAllBytes(path).Length == 1 && File.ReadAllBytes(path + ".previous").Length == 2);
            string fresh = Path.Combine(root, "fresh.sav");
            Check(!new Wa2GlobalProgress(fresh).Dirty && ReaderSaveStore.IsValid(fresh, Wa2GlobalProgress.Validate));
            // Plain settings retain their external text format under the same
            // publication/backup algorithm used by sealed binary state.
            string settings = Path.Combine(root, "SYSTEM.ini");
            byte[] first = "[DEFAULT]\nall_vol=195\n"u8.ToArray(), second = "[DEFAULT]\nall_vol=100\n"u8.ToArray();
            void Validate(byte[] bytes) { if (bytes.Length < 10) throw new InvalidDataException(); }
            ReaderSaveStore.Write(settings, first, Validate, seal: false);
            ReaderSaveStore.Write(settings, second, Validate, seal: false);
            Check(File.ReadAllBytes(settings).SequenceEqual(second) && File.ReadAllBytes(settings + ".previous").SequenceEqual(first));
            File.WriteAllBytes(settings + ".pending", first);
            try { ReaderSaveStore.Commit(settings + ".pending", settings, Validate, (_, _) => throw new IOException("Simulated interruption"), seal: false); }
            catch (IOException) { }
            Check(File.ReadAllBytes(settings).SequenceEqual(second));
            var ring = new ReaderRecoveryStore(Path.Combine(root, "recovery"), Validate);
            for (int n = 0; n < 5; n++) ring.Publish(path => ReaderSaveStore.Write(path, first, Validate));
            Check(Directory.GetFiles(Path.Combine(root, "recovery"), "*.sav").Length == 3);
            string latest = ring.Latest;
            try { ring.Publish(path => { File.WriteAllBytes(path + ".pending", second); throw new IOException("Interrupted"); }); } catch (IOException) { }
            Check(ring.Latest == latest);
            File.SetLastWriteTimeUtc(latest, new DateTime(2001, 1, 1)); Check(ring.Latest == latest);
            File.WriteAllBytes(latest, new byte[1]); Check(ring.Latest != null && ring.Latest != latest);
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine($"{checks} global progress and plain-settings durability cases passed.");
    }
}
