using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class SkillDataCsvImporter
{
    private const string SourceCsvPath = "Assets/Combat/SkillTest.csv";
    private const string OutputFolder = "Assets/Combat/Skill Data";
    private const string DefaultIconPath = "Assets/UI/Icons/skill-default.png";
    private const int VariableActionCost = -1;

    [MenuItem("CARPG/Import Skill Data CSV")]
    public static void Import()
    {
        if (!File.Exists(SourceCsvPath))
        {
            Debug.LogError($"Skill CSV was not found at '{SourceCsvPath}'.");
            return;
        }

        Sprite defaultIcon = AssetDatabase.LoadAssetAtPath<Sprite>(DefaultIconPath);
        if (defaultIcon == null)
        {
            Debug.LogError($"Default skill icon was not found at '{DefaultIconPath}'.");
            return;
        }

        List<List<string>> rows;
        try
        {
            rows = ParseCsv(File.ReadAllText(SourceCsvPath));
        }
        catch (Exception exception)
        {
            Debug.LogError($"Could not parse '{SourceCsvPath}': {exception.Message}");
            return;
        }

        var records = new List<SkillRecord>();
        var errors = new List<string>();
        int skillId = 1;

        foreach (List<string> row in rows)
        {
            if (row.All(string.IsNullOrWhiteSpace))
                continue;

            if (IsHeaderRow(row))
                continue;

            if (TryCreateRecord(row, skillId, out SkillRecord record, out string error))
                records.Add(record);
            else
                errors.Add($"Skill ID {skillId}: {error}");

            skillId++;
        }

        if (errors.Count > 0)
        {
            Debug.LogError("Skill CSV import cancelled:\n" + string.Join("\n", errors));
            return;
        }

        EnsureFolderExists(OutputFolder);
        Dictionary<int, SkillData> existingById = LoadExistingSkillsById();
        int created = 0;
        int updated = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (SkillRecord record in records)
            {
                bool isNew = !existingById.TryGetValue(record.SkillId, out SkillData asset);
                if (isNew)
                {
                    string expectedPath = $"{OutputFolder}/{SanitizeFilename(record.DisplayName)}.asset";
                    asset = AssetDatabase.LoadAssetAtPath<SkillData>(expectedPath);
                    isNew = asset == null;
                }

                if (isNew)
                {
                    asset = ScriptableObject.CreateInstance<SkillData>();
                    string filename = SanitizeFilename(record.DisplayName);
                    string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                        $"{OutputFolder}/{filename}.asset");
                    AssetDatabase.CreateAsset(asset, assetPath);
                    created++;
                }
                else
                {
                    updated++;
                }

                ApplyRecord(asset, record, defaultIcon);

                string currentPath = AssetDatabase.GetAssetPath(asset);
                string desiredFilename = SanitizeFilename(record.DisplayName);
                if (!string.Equals(Path.GetFileNameWithoutExtension(currentPath), desiredFilename,
                        StringComparison.Ordinal))
                {
                    string renameError = AssetDatabase.RenameAsset(currentPath, desiredFilename);
                    if (!string.IsNullOrEmpty(renameError))
                        Debug.LogWarning($"Could not rename '{currentPath}': {renameError}");
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        Debug.Log($"Imported {records.Count} skills from '{SourceCsvPath}': " +
                  $"{created} created, {updated} updated in '{OutputFolder}'.");
    }

    private static bool TryCreateRecord(
        IReadOnlyList<string> row,
        int skillId,
        out SkillRecord record,
        out string error)
    {
        record = null;
        error = null;

        if (row.Count < 7)
        {
            error = $"expected at least 7 columns, found {row.Count}.";
            return false;
        }

        string displayName = row[0].Trim();
        if (string.IsNullOrEmpty(displayName))
        {
            error = "Display Name is empty.";
            return false;
        }

        if (!Enum.TryParse(row[1].Trim(), true, out WeaponType weaponType) ||
            !Enum.IsDefined(typeof(WeaponType), weaponType))
        {
            error = $"'{row[1]}' is not a valid WeaponType.";
            return false;
        }

        if (!Enum.TryParse(row[2].Trim(), true, out SkillSlotType skillSlotType) ||
            !Enum.IsDefined(typeof(SkillSlotType), skillSlotType))
        {
            error = $"'{row[2]}' is not a valid skillSlotType.";
            return false;
        }

        string actionText = row[3].Trim();
        int actionCost;
        if (string.Equals(actionText, "x", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(actionText, "2x-1", StringComparison.OrdinalIgnoreCase))
            actionCost = VariableActionCost;
        else if (!int.TryParse(actionText, NumberStyles.Integer, CultureInfo.InvariantCulture, out actionCost))
        {
            error = $"'{row[3]}' is not a valid Action Count.";
            return false;
        }

        if (!int.TryParse(row[4].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int staminaCost))
        {
            error = $"'{row[4]}' is not a valid STM value.";
            return false;
        }

        string hitCountText = row[6].Trim();
        int hitCount = 0;
        if (hitCountText.Length == 0)
        {
            
        } 
        else if (hitCountText.Length > 0 &&
            !int.TryParse(hitCountText, NumberStyles.Integer, CultureInfo.InvariantCulture, out hitCount))
        {
            error = $"'{row[6]}' is not a valid HitCount.";
            return false;
        }

        var importantNumbers = new List<float>();
        for (int column = 7; column < row.Count; column++)
        {
            string value = row[column].Trim();
            if (string.IsNullOrEmpty(value))
                continue;

            if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
            {
                error = $"'{row[column]}' in column {column + 1} is not a valid number.";
                return false;
            }

            importantNumbers.Add(number);
        }

        record = new SkillRecord
        {
            SkillId = skillId,
            DisplayName = displayName,
            WeaponType = weaponType,
            SkillSlotType = skillSlotType,
            ActionCost = actionCost,
            StaminaCost = staminaCost,
            Description = row[5].Trim(),
            HitCount = hitCount,
            ImportantNumbers = importantNumbers
        };
        return true;
    }

    private static void ApplyRecord(SkillData asset, SkillRecord record, Sprite defaultIcon)
    {
        var serialized = new SerializedObject(asset);
        serialized.FindProperty("skillID").intValue = record.SkillId;
        serialized.FindProperty("weaponType").enumValueIndex = (int)record.WeaponType;
        serialized.FindProperty("skillSlotType").enumValueIndex = (int)record.SkillSlotType;
        serialized.FindProperty("displayName").stringValue = record.DisplayName;
        serialized.FindProperty("description").stringValue = record.Description;
        serialized.FindProperty("icon").objectReferenceValue = defaultIcon;
        serialized.FindProperty("actionCost").intValue = record.ActionCost;
        serialized.FindProperty("stmCost").intValue = record.StaminaCost;
        serialized.FindProperty("hitCount").intValue = record.HitCount;

        SerializedProperty numbers = serialized.FindProperty("importantNumbers");
        numbers.arraySize = record.ImportantNumbers.Count;
        for (int index = 0; index < record.ImportantNumbers.Count; index++)
            numbers.GetArrayElementAtIndex(index).floatValue = record.ImportantNumbers[index];

        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(asset);
    }

    private static Dictionary<int, SkillData> LoadExistingSkillsById()
    {
        var result = new Dictionary<int, SkillData>();
        foreach (string guid in AssetDatabase.FindAssets("t:SkillData", new[] { OutputFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SkillData asset = AssetDatabase.LoadAssetAtPath<SkillData>(path);
            if (asset == null)
                continue;

            if (asset.SkillID > 0 && !result.TryAdd(asset.SkillID, asset))
                Debug.LogWarning($"Duplicate Skill ID {asset.SkillID} found at '{path}'.");
        }

        return result;
    }

    private static void EnsureFolderExists(string folderPath)
    {
        string[] segments = folderPath.Split('/');
        string current = segments[0];
        for (int index = 1; index < segments.Length; index++)
        {
            string next = $"{current}/{segments[index]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, segments[index]);
            current = next;
        }
    }

    private static string SanitizeFilename(string displayName)
    {
        var invalid = new HashSet<char>(Path.GetInvalidFileNameChars()) { '/', '\\' };
        var builder = new StringBuilder(displayName.Length);
        foreach (char character in displayName.Trim())
            builder.Append(invalid.Contains(character) ? '_' : character);

        string filename = builder.ToString().Trim().TrimEnd('.');
        return string.IsNullOrWhiteSpace(filename) ? "Unnamed Skill" : filename;
    }

    private static bool IsHeaderRow(IReadOnlyList<string> row)
    {
        if (row.Count == 0)
            return false;

        string first = row[0].Trim();
        return string.Equals(first, "Display Name", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(first, "Name", StringComparison.OrdinalIgnoreCase);
    }

    private static List<List<string>> ParseCsv(string csv)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool quoted = false;

        for (int index = 0; index < csv.Length; index++)
        {
            char character = csv[index];
            if (quoted)
            {
                if (character == '"')
                {
                    if (index + 1 < csv.Length && csv[index + 1] == '"')
                    {
                        field.Append('"');
                        index++;
                    }
                    else
                    {
                        quoted = false;
                    }
                }
                else
                {
                    field.Append(character);
                }
            }
            else
            {
                switch (character)
                {
                    case '"':
                        quoted = true;
                        break;
                    case ',':
                        row.Add(field.ToString());
                        field.Clear();
                        break;
                    case '\r':
                        if (index + 1 < csv.Length && csv[index + 1] == '\n')
                            index++;
                        FinishRow(rows, row, field);
                        break;
                    case '\n':
                        FinishRow(rows, row, field);
                        break;
                    default:
                        field.Append(character);
                        break;
                }
            }
        }

        if (quoted)
            throw new FormatException("The final quoted field is not closed.");

        if (field.Length > 0 || row.Count > 0)
            FinishRow(rows, row, field);

        return rows;
    }

    private static void FinishRow(List<List<string>> rows, List<string> row, StringBuilder field)
    {
        row.Add(field.ToString());
        field.Clear();
        rows.Add(new List<string>(row));
        row.Clear();
    }

    private sealed class SkillRecord
    {
        public int SkillId;
        public string DisplayName;
        public WeaponType WeaponType;
        public SkillSlotType SkillSlotType;
        public int ActionCost;
        public int StaminaCost;
        public string Description;
        public int HitCount;
        public List<float> ImportantNumbers;
    }
}
