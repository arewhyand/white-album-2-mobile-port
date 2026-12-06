// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Godot;

internal static class Wa2StoryHaptics
{
    internal const string Preference = "story_haptics";
    private readonly record struct Pulse(float Strength, float Sharpness, float Duration = 0,
        float Time = 0, float Attack = 0, float Release = 0);

    // The kick sound begins about 50 ms after the script starts the effect.
    private static readonly Pulse[] ShinKick = [
        new(.92f, .82f, Time: .050f),
        new(.64f, .26f, .075f, .060f, Release: .015f)
    ];

    // Three short motor bursts spaced three beats apart in the 16 Hz ring sound.
    private static readonly Pulse[] PhoneRing = [
        new(.76f, .27f, .130f, 0, .012f, .014f),
        new(.73f, .27f, .125f, .1875f, .012f, .014f),
        new(.68f, .24f, .105f, .375f, .012f, .014f)
    ];

    private static readonly Pulse[] TextAlert = [new(.37f, .48f, .035f, Release: .010f)];
    private static readonly Pulse[] KazusaPunch = [new(.67f, .72f, Time: .035f)];
    private static readonly Pulse[] TableBump = [new(.52f, .22f, .062f, .045f, Release: .018f)];
    private static readonly Pulse[] FistOnTable = [
        new(.68f, .46f, Time: .045f), new(.38f, .18f, .062f, .053f, Release: .020f)
    ];

    [DllImport("__Internal")]
    private static extern void wa2_phone_haptic([In] byte[] pattern,int length,[MarshalAs(UnmanagedType.LPUTF8Str)] string controller);

    private static bool Enabled(Wa2EngineMain game) =>
        game.Script != null && game.Prefs.GetConfig(Preference) == 1 && !game.CanSkip();

    // The common phone sounds retain the same meaning across the base and
    // localized banks. Shared landline/ringback sounds need scene context.
    private static Pulse[] PhoneSound(string script, int sound, uint position, bool looping) => (script, sound, position) switch {
        // One incoming call starts the same non-looping sample twice in succession.
        ("1011", 8193, 67784 or 68224) => null,
        (_, 8193, _) => PhoneRing,
        (_, 8459 or 8236, _) => TextAlert,
        ("2513", 2206, _) when looping => PhoneRing,
        ("7200", 2206, _) when !looping => TextAlert,
        ("2020" or "2306" or "2402" or "2502" or "2503" or "2513" or "3104" or "3207" or "3904" or "6102", 2201, _) => PhoneRing,
        _ => null
    };

    // Some scenes present a new phone event without a dedicated phone sound.
    // These are literal VM message IDs shared by the original and both English banks.
    internal static void PlayPhoneMessage(Wa2EngineMain game, int passage)
    {
        if(!Enabled(game))return;
        var script=game.Script;
        Pulse[] pulses=(script.ScriptName,passage) switch {
            ("2028",150) or ("2029",612) => PhoneRing,
            ("2321",182) => TextAlert,
            _ => null
        };
        PlayPattern(script,-1,pulses);
    }

    // Positions follow the sound opcode in the original and verified localized
    // bytecode. Anchoring to the authored sound preserves its timing and avoids
    // triggering when the engine draws an existing line after a load.
    internal static void Play(Wa2EngineMain game, int sound, bool looping = false)
    {
        if(!Enabled(game))return;
        var script=game.Script;
        var phone=PhoneSound(script.ScriptName,sound,script.ScriptPos,looping);
        if(phone!=null)
        {
            PlayPattern(script,sound,phone);
            return;
        }
        if(Wa2GameData.Current?.IsSpecialContents!=false)return;
        Pulse[] pulses = (script.ScriptName, sound, script.ScriptPos) switch {
            ("1004", 504, 42760 or 42920) => [new(.65f, .48f, Time: .010f), new(.45f, .17f, .085f, .040f, .028f, .020f)], // 190. Door strike and the frame shuddering.
            ("1005", 7, 34528 or 34808) => KazusaPunch, // keyboardist introduction
            ("1005", 9, 195416 or 196616) => ShinKick, // passage 906
            ("1007", 8113, 81344 or 81944) => [new(.49f, .65f, Time: .015f)], // 396. Startled awake.
            ("1010", 8007, 1804 or 1964) => [new(.35f, .48f, Time: .040f)], // 7. Light study-session tap.
            ("2005", 8007, 50560 or 51240) => [new(.46f, .65f, Time: .040f)], // 230. First kitchen impact.
            ("2005", 8268, 51188 or 51868) => [new(.63f, .31f, .068f, .130f, Release: .018f)], // 233. The heavier contact follows the sound's lead-in.
            ("2007", 4, 32364 or 33084) => TableBump, // Izumi bumps her head
            ("2007", 23, 46792 or 47552) => [new(.62f, .32f, Time: .045f), new(.36f, .16f, .060f, .055f, Release: .018f)], // 241. Dull bump after slipping.
            ("2019", 13, 160464 or 162304) => [new(.35f, .66f, Time: .030f)], // 759. Hand pushed aside.
            ("2019", 13, 168248 or 170128) => [new(.54f, .72f, Time: .030f)], // 809. The repeated gesture is more forceful.
            ("2024", 8152, 66644 or 67244) => [new(.51f, .25f, .085f, .055f, .010f, .018f), new(.33f, .33f, Time: .515f)], // 304. Two opening jostles in the longer commotion.
            ("2313", 8070, 28316 or 28436) => [new(.57f, .22f, .105f, .168f, .025f, .026f)], // 81. Rounded body contact as the sound swells.
            ("2313", 205, 256276 or 204004) => [new(.34f, .76f, Time: .015f)], // 1246. Box corner taps the head.
            ("3008", 9, 2764) => FistOnTable, // conference room
            ("3009", 8064, 36732 or 36812) => [new(.48f, .52f, Time: .080f)], // 134. Hand pulled away.
            ("3013", 8420, 172236 or 173316) => [new(.31f, .10f, .072f, .100f, .018f, .015f)], // 762. Gentle fingertip contact.
            ("3016", 7, 63192 or 63792) => [new(.68f, .78f, Time: .075f)], // 338. Sudden cheek impact.
            ("3101", 1900, 4892 or 4972) => [new(.38f, .49f, Time: .015f), new(.36f, .49f, Time: .645f)], // 12. Two soft knocks across a closed door.
            ("3210", 12, 218600 or 219580) => [new(.81f, .83f, Time: .185f)], // 920. Firm contact after the quiet lead-in.
            ("1010_030", 8217, 64584 or 64944) => [new(.52f, .12f, .116f, Attack: .012f, Release: .035f)], // 317. Snow cushions the landing.
            ("1010_050", 8113, 404) => [new(.56f, .63f, Time: .015f)], // 1. Sudden wake-up tap.
            _ => default
        };
        PlayPattern(script,sound,pulses);
    }

    private static void PlayPattern(Wa2Script script, int sound, Pulse[] pulses)
    {
        if (pulses is not { Length: > 0 }) return;
        string controller=Wa2ControllerSettings.ActiveDevice is int device && Wa2ControllerSettings.StoryVibration?Input.GetJoyName(device):null;
        if (OS.GetName() == "Android" && Engine.HasSingleton("Wa2Android"))
            PlayAndroid(pulses,Engine.GetSingleton("Wa2Android"),controller);
#if DEBUG
        if (Wa2UiInspection.Enabled)
            GD.Print($"Story haptic {script.ScriptName} {sound} {System.Text.Encoding.UTF8.GetString(Encode(pulses))}");
#endif
        if (OS.GetName() != "iOS") return;
        byte[] pattern=Encode(pulses);
        wa2_phone_haptic(pattern,pattern.Length,controller);
    }

    private static float AndroidDuration(Pulse pulse) => pulse.Duration > 0 ? pulse.Duration : .025f;

    private static void PlayAndroid(Pulse[] pulses,GodotObject android,string controller)
    {
        // Sample the authored envelope once. Android accepts it as a single waveform,
        // so a second pulse can overlap the first without replacing it.
        const int stepMillis = 5;
        int endMillis = (int)Math.Ceiling(pulses.Max(pulse => pulse.Time + AndroidDuration(pulse)) * 1000);
        var timings = new List<int>();
        var amplitudes = new List<int>();
        for (int elapsed = 0; elapsed < endMillis; elapsed += stepMillis)
        {
            float time = (elapsed + stepMillis * .5f) / 1000f;
            float strength = 0;
            foreach (var pulse in pulses)
            {
                float since = time - pulse.Time;
                float remaining = AndroidDuration(pulse) - since;
                if (since < 0 || remaining <= 0) continue;
                float attack = pulse.Attack > 0 ? Math.Min(1, since / pulse.Attack) : 1;
                float release = pulse.Release > 0 ? Math.Min(1, remaining / pulse.Release) : 1;
                strength = Math.Max(strength, pulse.Strength * Math.Min(attack, release));
            }
            int amplitude = Mathf.RoundToInt(Mathf.Clamp(strength, 0, 1) * 255);
            int duration = Math.Min(stepMillis, endMillis - elapsed);
            if (amplitudes.Count > 0 && amplitudes[^1] == amplitude) timings[^1] += duration;
            else { timings.Add(duration); amplitudes.Add(amplitude); }
        }
        android.Call("playStoryHaptic",timings.ToArray(),amplitudes.ToArray(),controller??"");
    }
    private static byte[] Encode(Pulse[] pulses)
    {
        using var buffer=new MemoryStream();
        using(var writer=new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber("Version",1);
            writer.WriteStartArray("Pattern");
            foreach(var pulse in pulses)
            {
                writer.WriteStartObject();
                writer.WriteStartObject("Event");
                writer.WriteString("EventType",pulse.Duration>0?"HapticContinuous":"HapticTransient");
                writer.WriteNumber("Time",pulse.Time);
                if(pulse.Duration>0)writer.WriteNumber("EventDuration",pulse.Duration);
                writer.WriteStartArray("EventParameters");
                Parameter(writer,"HapticIntensity",pulse.Strength);
                Parameter(writer,"HapticSharpness",pulse.Sharpness);
                if(pulse.Attack>0)Parameter(writer,"AttackTime",pulse.Attack);
                if(pulse.Release>0)Parameter(writer,"ReleaseTime",pulse.Release);
                writer.WriteEndArray();
                writer.WriteEndObject();
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }
        return buffer.ToArray();
    }

    private static void Parameter(Utf8JsonWriter writer,string id,float value)
    {
        writer.WriteStartObject();
        writer.WriteString("ParameterID",id);
        writer.WriteNumber("ParameterValue",value);
        writer.WriteEndObject();
    }
}
