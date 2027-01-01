// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using Xunit;
namespace Motif.Integration;
public sealed class BackupTests : IDisposable
{
    readonly DirectoryInfo temp=Directory.CreateTempSubdirectory("Motif-backup-");
    public void Dispose()=>temp.Delete(true);
    [Theory]
    [InlineData("assignments.json", true)]
    [InlineData("assignments.json", false)]
    [InlineData("browser.json", true)]
    [InlineData("browser.json", false)]
    public void InterruptedProfileWrite(string name, bool beforeStartup)
        => Plugin.InterruptedProfileWrite(temp.FullName, name, beforeStartup);
    [Fact] public void PendingAssignmentsProtectMusic()=>Plugin.PendingAssignmentsProtectMusic(temp.FullName);
    [Theory]
    [InlineData(662)]
    [InlineData(6712)]
    [InlineData(710)]
    public void UpgradeAndRecoverLegacySet(int version)=>Plugin.UpgradeAndRecoverLegacySet(temp.FullName,version);
    [Fact] public void VersionRotation()=>Plugin.VersionRotation(temp.FullName);
    [Fact] public void PortableSettings()=>Plugin.PortableSettings(temp.FullName);
    [Fact] public void RestoreStress()=>Plugin.RestoreStress(temp.FullName);
    [Fact] public void DamagedJournal()=>Plugin.DamagedJournal(temp.FullName);
    [Fact] public void JournalConflict()=>Plugin.JournalConflict(temp.FullName);
    [Fact] public void PortableExport()=>Plugin.PortableExport(temp.FullName);
    [Fact] public void ConflictingSong()=>Plugin.ConflictingSong(temp.FullName);
    [Fact] public void RollbackRestore()=>Plugin.RollbackRestore(temp.FullName);
    [Fact] public void CrashRestore()=>Plugin.CrashRestore(temp.FullName);
    [Fact] public void InvalidArchive()=>Plugin.InvalidArchive(temp.FullName);
    [Fact] public void ChangedSelection()=>Plugin.ChangedSelection(temp.FullName);
    [Fact] public void BackupWorkflow()=>Plugin.BackupWorkflow(temp.FullName);
    [Fact] public void UnfinishedSave()=>Plugin.UnfinishedSave(temp.FullName);
    [Fact] public void BackupRetry()=>Plugin.BackupRetry(temp.FullName);
    [Fact] public void BadCatalog()=>Plugin.BadCatalog(temp.FullName);
}
