using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class HuskTeamBuilder : MonoBehaviour
{
    internal const int TeamSize = 2;
    [SerializeField] private Transform[] slots;
    [SerializeField] private SavedHusks savedHusks;
    [SerializeField] private Transform gridContainer;
    [SerializeField] private SelectableHuskBuild selectableHuskBuildPrefab;
    [SerializeField] private OnTeamHuskDisplay onTeamHuskDisplayPrefab;

    private readonly HuskBuild[] team = new HuskBuild[TeamSize];
    private readonly OnTeamHuskDisplay[] slotDisplays = new OnTeamHuskDisplay[TeamSize];
    private readonly List<SelectableHuskBuild> entries = new();
    private bool refreshPending;

    public bool IsLocked { get; private set; }

    public IReadOnlyList<HuskBuild> GetSelectedBuilds() => team.Where(build => build != null).ToArray();

    private void Start()
    {
        savedHusks.OnSavedHusksChanged += UpdateTeamBuilder;
        UpdateTeamBuilder();
    }

    private void OnDestroy()
    {
        savedHusks.OnSavedHusksChanged -= UpdateTeamBuilder;
    }

    public void SetLocked(bool locked)
    {
        if (IsLocked == locked)
            return;

        IsLocked = locked;
        foreach (OnTeamHuskDisplay display in slotDisplays)
        {
            if (display != null)
                display.SetInteractable(!locked);
        }

        if (!locked && refreshPending)
        {
            UpdateTeamBuilder();
            return;
        }

        foreach (SelectableHuskBuild entry in entries)
            entry.SetInteractable(!locked);
    }

    public void UpdateTeamBuilder()
    {
        if (IsLocked)
        {
            refreshPending = true;
            return;
        }

        refreshPending = false;
        IReadOnlyList<HuskBuild> builds = savedHusks.Builds;
        for (int i = 0; i < team.Length; i++)
        {
            HuskBuild build = team[i];
            if (build == null)
                continue;

            if (builds.Contains(build))
                slotDisplays[i].Refresh(build);
            else
                ClearTeamSlot(i);
        }

        foreach (SelectableHuskBuild entry in entries)
        {
            entry.gameObject.SetActive(false);
            Destroy(entry.gameObject);
        }
        entries.Clear();

        foreach (HuskBuild build in builds)
        {
            SelectableHuskBuild entry = Instantiate(selectableHuskBuildPrefab, gridContainer);
            entry.Initialize(this, build);
            entries.Add(entry);
        }
    }

    internal int GetTeamIndex(HuskBuild build) => Array.IndexOf(team, build);

    public bool TryAddToTeam(HuskBuild build, out int teamIndex)
    {
        if (IsLocked)
        {
            teamIndex = -1;
            return false;
        }

        teamIndex = GetTeamIndex(build);
        if (teamIndex >= 0)
            return true;

        teamIndex = Array.IndexOf(team, null);
        if (teamIndex < 0)
            return false;

        OnTeamHuskDisplay display = Instantiate(onTeamHuskDisplayPrefab, slots[teamIndex]);
        display.Initialize(this, build);
        slotDisplays[teamIndex] = display;
        team[teamIndex] = build;
        return true;
    }

    internal bool TryRemoveFromTeam(HuskBuild build)
    {
        if (IsLocked)
            return false;

        int teamIndex = GetTeamIndex(build);
        if (teamIndex < 0)
            return false;

        ClearTeamSlot(teamIndex);
        foreach (SelectableHuskBuild entry in entries)
            entry.RefreshTeamIndex();

        return true;
    }

    private void ClearTeamSlot(int index)
    {
        GameObject display = slotDisplays[index].gameObject;
        display.SetActive(false);
        Destroy(display);
        slotDisplays[index] = null;
        team[index] = null;
    }
}
