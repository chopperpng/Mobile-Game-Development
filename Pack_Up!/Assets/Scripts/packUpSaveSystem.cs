using System;
using System.IO;
using UnityEngine;

// Plain data only; no scene objects or references are written to disk.
[Serializable]
public class PackUpSaveData
{
    public int version;
    // 1 = working, 2 = parcel result, 3 = day complete, 4 = game over.
    public int stage;
    public int day, money, completedCustomers, customerQuota, strikes;
    public float timeRemaining;
    public int boxLevel, protectionLevel, tapeLevel, postageLevel;
    public int lastScoreMask, lastReward;
    public string failureReason;
    public orderRequirements.boxRequirements box;
    public orderRequirements.protectionRequirements protection;
    public orderRequirements.tapeRequirements tape;
    public orderRequirements.postageRequirements postage;

    public bool IsValid()
    {
        if (version != 1 || stage < 1 || stage > 4 || day < 1 ||
            money < 0 || customerQuota < 1 || customerQuota > 12 ||
            completedCustomers < 0 || completedCustomers > customerQuota ||
            strikes < 0 || strikes > completedCustomers ||
            float.IsNaN(timeRemaining) || float.IsInfinity(timeRemaining) ||
            timeRemaining < 0f || !ValidLevel(boxLevel) ||
            !ValidLevel(protectionLevel) || !ValidLevel(tapeLevel) ||
            !ValidLevel(postageLevel) || lastScoreMask < 0 ||
            lastScoreMask > 15 || lastReward < 0 || box == null ||
            protection == null || tape == null || postage == null)
            return false;

        if (stage == 1 && (completedCustomers >= customerQuota || timeRemaining <= 0f))
            return false;
        if (stage == 2 && (completedCustomers == 0 || lastReward > money))
            return false;
        if (stage == 3 && completedCustomers != customerQuota)
            return false;

        // Exactly one option in each exclusive category, and all unlocked.
        return ValidChoice(boxLevel, box.smallBox, box.mediumBox,
                   box.largeBox, box.extraLargeBox) &&
               ValidChoice(protectionLevel, protection.noProtection,
                   protection.packingPeanuts, protection.bubbleWrap,
                   protection.foamProtection) &&
               ValidChoice(tapeLevel, tape.oneTapeStrip, tape.twoTapeStrips,
                   tape.fourTapeStrips, tape.sixTapeStrips) &&
               ValidChoice(Mathf.Min(postageLevel, 2), postage.standardPostage,
                   postage.expressPostage) &&
               (!postage.fragileLabel || postageLevel >= 3) &&
               (!postage.thisWayUpLabel || postageLevel >= 4);
    }

    private static bool ValidLevel(int level) => level >= 1 && level <= 4;

    private static bool ValidChoice(int unlocked, params bool[] options)
    {
        int count = 0;
        for (int i = 0; i < options.Length; i++)
        {
            if (!options[i]) continue;
            if (i >= unlocked) return false;
            count++;
        }
        return count == 1;
    }
}

public static class PackUpSaveSystem
{
    public static string SavePath => Path.Combine(Application.persistentDataPath, "packup-save.json");
    private static string BackupPath => SavePath + ".bak";
    private static string TempPath => SavePath + ".tmp";

    private static bool TryRead(string path, out PackUpSaveData data)
    {
        data = null;
        try
        {
            if (!File.Exists(path)) return false;
            // Save files are small. Reject unexpected large files.
            if (new FileInfo(path).Length > 65536) return false;
            PackUpSaveData candidate = JsonUtility.FromJson<PackUpSaveData>(File.ReadAllText(path));
            if (candidate == null || !candidate.IsValid()) return false;
            data = candidate;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Cannot read Pack Up save: " + e.Message);
            return false;
        }
    }

    public static bool TryLoad(out PackUpSaveData data, out string notice)
    {
        if (TryRead(SavePath, out data))
        {
            notice = "Saved run restored.";
            return true;
        }
        if (TryRead(BackupPath, out data))
        {
            notice = "Recovered previous checkpoint from backup.";
            Debug.LogWarning(notice);
            return true;
        }
        notice = File.Exists(SavePath) || File.Exists(BackupPath)
            ? "No valid save found. Started a fresh run."
            : "New run started.";
        if (File.Exists(SavePath) || File.Exists(BackupPath)) Debug.LogWarning(notice);
        return false;
    }

    public static bool TrySave(PackUpSaveData data)
    {
        try
        {
            if (!data.IsValid()) throw new InvalidDataException("Invalid checkpoint.");
            Directory.CreateDirectory(Application.persistentDataPath);

            // Write and flush the candidate before changing the existing save.
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(data, true));
            using (FileStream stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            if (!TryRead(TempPath, out _)) throw new InvalidDataException("Temporary save failed validation.");

            if (File.Exists(SavePath))
            {
                if (TryRead(SavePath, out _))
                {
                    // A valid primary remains until its rename. After that,
                    // the backup remains until the new primary is in place.
                    if (File.Exists(BackupPath)) File.Delete(BackupPath);
                    File.Move(SavePath, BackupPath);
                }
                else
                {
                    // Never replace a known-good backup with a broken primary.
                    File.Delete(SavePath);
                }
            }
            File.Move(TempPath, SavePath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Pack Up save failed: " + e.Message);
            return false;
        }
    }
}
