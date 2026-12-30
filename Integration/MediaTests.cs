// SPDX-License-Identifier: AGPL-3.0-only
using System;
using System.IO;
using Xunit;
namespace Motif.Integration;

// Each test owns a new directory. No real library, user media or playback device.
public sealed class MediaTests : IDisposable
{
    readonly DirectoryInfo temp = Directory.CreateTempSubdirectory("Motif-media-");
    public void Dispose() => temp.Delete(true);

    [Fact]
    public void AnimationObservationIgnoresHistoryAndLeavesMediaIntact()
    {
        var file=Path.Combine(temp.FullName,"slot.pap");
        var log=Path.Combine(temp.FullName,"fixture.log");
        File.WriteAllText(file,"test");
        const string line="[INF] [MareSempiterne] [FileUp] [UploadStreams() uploading A94A8FE5CCB19BA61C4C0873D391E987982FBBD3]: Starting.\n";
        File.WriteAllText(log,line);
        using var stop=new System.Threading.CancellationTokenSource();
        try{
            var rows=UploadWatch.Animations(log,[file,file+".missing"],stop.Token);
            File.AppendAllText(log,line);
            Assert.True(System.Threading.SpinWait.SpinUntil(()=>rows[0].Attempts>0,5000));
            Assert.Equal(1,rows[0].Attempts);
            Assert.Equal(UploadWatch.Phase.Unavailable,rows[1].State);
            Assert.Equal("test",File.ReadAllText(file));
        }finally{stop.Cancel();}
    }

    [Fact]
    public void StartupRecoversEmptyReadOnlySoundtrackWithoutTouchingOtherFiles()
    {
        var owner=Guid.NewGuid();
        var token=Guid.NewGuid().ToString("N");
        var scratch=temp.CreateSubdirectory("scratch");
        var mods=temp.CreateSubdirectory("mods");
        var folder=mods.CreateSubdirectory("Motif-Soundtrack-"+token);
        var journal=Path.Combine(scratch.FullName,"active");
        var set=Path.Combine(temp.FullName,"show.motif");
        var song=Path.Combine(mods.FullName,"set.scd");
        File.WriteAllText(set,"existing routine");
        File.WriteAllText(song,"unrelated soundtrack");
        File.WriteAllText(journal,owner.ToString("N")+"/"+token);
        File.WriteAllText(Path.Combine(scratch.CreateSubdirectory(token).FullName,"published"),mods.FullName);
        var published=Path.Combine(folder.FullName,"set.scd");
        File.WriteAllText(published,"temporary");
        var prep=new SoundPreparation(scratch.FullName,()=>owner,(_,_,_)=>throw new InvalidOperationException(),
            (id,tag)=>id==owner&&tag=="Motif.Sound."+token?0:7,_=>"",()=>{},()=>mods.FullName);
        folder.Attributes|=FileAttributes.ReadOnly;
        try{
            using(File.OpenRead(published)){
                prep.Recover();
                Assert.True(prep.CleanupBlocked);
                Assert.True(File.Exists(journal));
                Assert.Equal("temporary",File.ReadAllText(published));
            }
            prep.RetryCleanup();
            Assert.False(prep.Busy);
            Assert.False(File.Exists(journal));
            Assert.Empty(folder.GetFileSystemInfos());
            Assert.Equal("existing routine",File.ReadAllText(set));
            Assert.Equal("unrelated soundtrack",File.ReadAllText(song));
        }finally{if(Directory.Exists(folder.FullName))File.SetAttributes(folder.FullName,FileAttributes.Normal);}
    }

    [Fact] public void SectionWrapsAndSeekStartsInsideTrim() => Plugin.SectionContract(temp.FullName);
    [Fact] public void StereoGainAndFadeArePerFrame() => Plugin.StereoContract(temp.FullName);
    [Fact] public void UnsupportedInputReleasesHandles() => Plugin.AudioErrorContract(temp.FullName);
    [Fact] public void ImportReportsDuplicatesAndFailures() => Plugin.ImportContract(temp.FullName);
    [Fact] public void OnlyPlayableCopiesAreReused() => Plugin.DuplicateContract(temp.FullName);
    [Fact] public void RemovedCopyReturnsWithoutDuplication() => Plugin.RestoreTrackContract(temp.FullName);
    [Fact] public void DamagedCatalogProtectsCopiesUntilValidReload() => Plugin.CatalogContract(temp.FullName);
    [Fact] public void DamagedPlaylistLocksWritesUntilRepair() => Plugin.BookContract(temp.FullName);
    [Fact] public void OutsideReferencesStayOutsideLibrary() => Plugin.PathContract(temp.FullName);
    [Fact] public void OnlyUnusedManagedCopiesCanBeDeleted() => Plugin.DeleteContract(temp.FullName);
    [Fact] public void MigrationRemapsAndPreservesOriginals() => Plugin.MigrationContract(temp.FullName);
    [Fact] public void InvalidMigrationNeverReplacesExistingFiles() => Plugin.MigrationGuardContract(temp.FullName);
    [Fact] public void MissingQueueStopsEvenOnRepeat() => Plugin.QueueErrorContract(temp.FullName);
    [Fact] public void FloatWaveGainClampsAtBothLimits() => Plugin.FloatContract(temp.FullName);
}
