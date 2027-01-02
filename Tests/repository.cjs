// SPDX-License-Identifier: AGPL-3.0-only
const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const {execFileSync, spawnSync} = require('node:child_process');
const root = path.resolve(__dirname,'..');
const read = name => fs.readFileSync(path.join(root,name),'utf8');
test('Alpha Run Set and the guide offer only the two supported PlayerSync channels',()=>{
  const panel=read('Experiments/Soundtrack/Panel.txt');
  for(const text of [panel,read('Motif-Wiki.md'),read('Motif-Wiki.html')]){
    for(const label of ['SFX / Enhanced','BGM / Jingle']) assert.ok(text.includes(label));
    assert.doesNotMatch(text,/Labs \/ PlayerSync audio|Group sync test|Group choreography preview/i);
  }
  assert.ok(read('Motif-Wiki.md').includes('Settings > Mods > Advanced > Show Motif Live'));
});
test('manifest agrees with the assembly and public credit',()=>{
  const manifest=JSON.parse(read('Motif.json'));
  assert.equal(manifest.Author,'Cilian');
  assert.equal(manifest.InternalName,'Motif');
  assert.match(manifest.AssemblyVersion,/^\d+\.\d+\.\d+\.\d+$/);
  assert.ok(read('Motif.cs').includes('AssemblyVersion("'+manifest.AssemblyVersion+'")'));
});
test('license, attribution and contributor entry points ship with source',()=>{
  assert.match(read('LICENSE'),/GNU AFFERO GENERAL PUBLIC LICENSE/);
  assert.match(read('NOTICE.txt'),/AGPL-3.0-only/);
  assert.match(read('NAudio-LICENSE.txt'),/Mark Heath/);
  assert.match(read('THIRD-PARTY-NOTICES.txt'),/NAudio/);
  const script=read('package.ps1');
  for(const file of ['LICENSE','NOTICE.txt','NAudio-LICENSE.txt','THIRD-PARTY-NOTICES.txt',
    'SECURITY.md','RELEASING.md','CONTRIBUTING.md','Tests/repository.cjs','.gitignore',
    '.github/ISSUE_TEMPLATE/bug.md','.github/ISSUE_TEMPLATE/feature.md','.github/ISSUE_TEMPLATE/config.yml',
    '.github/workflows/timing.yml','.github/pull_request_template.md']){
    assert.ok(read(file).trim() && script.includes("'"+file+"'"),file);
  }
});
test('local links in project entry points resolve',()=>{
  for(const file of ['README.md','CONTRIBUTING.md','SECURITY.md','RELEASING.md']){
    for(const [,link] of read(file).matchAll(/\]\(([^)]+)\)/g)){
      if(/^(https?:|#)/.test(link))continue;
      const [name,anchor]=link.split('#');
      assert.ok(fs.existsSync(path.join(root,name)),link);
      if(name==='Motif-Wiki.md' && anchor)assert.ok(read('Motif-Wiki.html').includes('id="'+anchor+'"'),link);
    }
  }
});
test('PR diff detects removed code and rejects deleted tests',t=>{
  const cwd=fs.mkdtempSync(path.join(require('node:os').tmpdir(),'motif-pr-'));
  t.after(()=>fs.rmSync(cwd,{recursive:true,force:true}));
  const git=(...args)=>execFileSync('git',args,{cwd,encoding:'utf8',stdio:['ignore','pipe','pipe']}).trim();
  git('init','-q');
  const commit=()=>{
    git('add','-A');
    git('-c','user.name=Fixture','-c','user.email=test@example.invalid','-c','commit.gpgsign=false','commit','-qm','test');
    return git('rev-parse','HEAD');
  };
  const write=(name,data)=>fs.writeFileSync(path.join(cwd,name),data);
  fs.mkdirSync(path.join(cwd,'Integration'));
  write('Old File.cs','before');write('Integration/OldTests.cs','original');
  const base=commit();
  const check=head=>spawnSync(process.execPath,[path.join(root,'.github/test-changes.cjs'),base,head],{cwd,encoding:'utf8'});
  fs.unlinkSync(path.join(cwd,'Old File.cs'));fs.unlinkSync(path.join(cwd,'Integration/OldTests.cs'));
  const fail=check(commit());
  assert.equal(fail.status,1);assert.match(fail.stderr,/Windows plugin/);
  write('Integration/UpdatedTests.cs','regression');
  const pass=check(commit());assert.equal(pass.status,0,pass.stderr);
});

test('the Windows release entry point remains at the repository root',()=>{
  assert.match(read('release-check.ps1'), /integration-tests\.ps1/);
});

test('distribution plans isolate the Alpha and tester feeds without building', t=>{
  const dir=fs.mkdtempSync(path.join(require('node:os').tmpdir(),'motif-feed-'));
  t.after(()=>fs.rmSync(dir,{recursive:true,force:true}));
  fs.copyFileSync(path.join(root,'package.ps1'),path.join(dir,'package.ps1'));
  const plan=(manifest,...args)=>{
    fs.writeFileSync(path.join(dir,'Motif.json'),JSON.stringify(manifest));
    return spawnSync('pwsh',['-NoProfile','-File','package.ps1','-Plan',...args],
      {cwd:dir,encoding:'utf8'});
  };
  const old={InternalName:'Motif',AssemblyVersion:'0.7.4.7',
    IconUrl:'https://raw.githubusercontent.com/WholeHorizon/Motif-PreAlpha/main/icon.png'};
  const base='https://github.com/WholeHorizon/Motif/releases/download/v0.12.10.0';
  const candidate={...old,AssemblyVersion:'0.12.10.0',Changelog:'0.12.10.0 Alpha',IconUrl:'https://raw.githubusercontent.com/WholeHorizon/Motif/2c8a90790b4b3d03c47838ac95009f2e091f1ff1/icon.png'};
  const alpha=['-Channel','Alpha'];
  const preview=plan(old);
  assert.equal(preview.status,0,preview.stderr);
  assert.equal(JSON.parse(preview.stdout)[0].DownloadLinkUpdate,old.IconUrl.replace('icon.png','Motif-0.7.4.7.zip'));
  assert.match(plan(old,...alpha).stderr,/Alpha requires/);
  assert.match(plan(candidate).stderr,/Select the Alpha channel/);
  assert.match(plan(candidate,...alpha,'-Tester746').stderr,/Alpha requires/);
  assert.match(plan({...candidate,IconUrl:old.IconUrl},...alpha).stderr,/Icon URL/);
  assert.match(plan({...candidate,Changelog:'old'},...alpha).stderr,/changelog/);
  const result=plan(candidate,...alpha);
  assert.equal(result.status,0,result.stderr);
  assert.doesNotMatch(result.stdout,/PreAlpha/);
  const [feed]=JSON.parse(result.stdout);
  assert.equal(feed.RepoUrl,'https://github.com/WholeHorizon/Motif');
  for(const op of ['Install','Update','Testing'])
    assert.equal(feed['DownloadLink'+op],base+'/Motif-0.12.10.0.zip');
  assert.equal(fs.existsSync(path.join(dir,'dist')),false);
});

test('Alpha metadata and user-facing version agree with the release preview',()=>{
  const manifest=JSON.parse(read('Motif.json'));
  const publicVersion=value=>value.replace(/\.0$/, '');
  assert.equal(publicVersion('0.8.3.0'),'0.8.3');
  assert.equal(publicVersion('0.8.3.1'),'0.8.3.1');
  const version=publicVersion(manifest.AssemblyVersion);
  assert.ok(manifest.Changelog.startsWith(manifest.AssemblyVersion+' Alpha'));
  assert.ok(read('NOTICE.txt').includes('Motif-Source-v'+manifest.AssemblyVersion+'.zip'));
  assert.ok(read('Motif.cs').includes('By Cilian    /    Alpha    '));
  assert.ok(read('README.md').includes('Motif '+version+' Alpha'));
  for(const file of ['Motif-Wiki.md','Motif-Wiki.html']) assert.ok(read(file).includes(version+' · Alpha'));
  const result=spawnSync('pwsh',['-NoProfile','-File','package.ps1','-Channel','Alpha','-Plan'],{cwd:root,encoding:'utf8'});
  assert.equal(result.status,0,result.stderr);
  assert.equal(JSON.parse(result.stdout)[0].AssemblyVersion,manifest.AssemblyVersion);
});

test('Alpha source archive includes the soundtrack build and test inputs',()=>{
  const script=read('package.ps1');
  const build=read('build.ps1');
  assert.doesNotMatch(build,/dist\/BgmRecovery|\$SoundtrackLab/i);
  assert.match(read('release-check.ps1'),/Soundtrack\.dll --test/);
  for(const name of ['Compiler.cs','SetBank.cs','PerformanceClock.cs','SoundPreparation.cs','UploadWatch.cs',
    'Panel.txt','Checks.cs','CountdownChecks.cs','PreparationChecks.cs','Soundtrack.csproj','build.ps1',
    'Assets/header.bin','Assets/match.scd','Assets/beam.tmb','Assets/smirk.tmb']){
    assert.ok(script.includes("'"+name+"'")&&fs.existsSync(path.join(root,'Experiments/Soundtrack',name)),name);
  }
});

test('the encoder and its license ship with source and runtime, with no external process',()=>{
  const script=read('package.ps1');
  for(const name of ['OggVorbisEncoder.dll','OggVorbisEncoder-LICENSE.txt']){
    for(const list of ['$inputs=', '$files=']){
      const row=script.split(/\r?\n/).find(line=>line.startsWith(list));
      assert.ok(row.includes("'"+name+"'"),list+name);
    }
    assert.ok(fs.statSync(path.join(root,name)).size>0);
  }
  const bank=read('Experiments/Soundtrack/SetBank.cs');
  assert.doesNotMatch(bank,/Process\.Start|VFXEditor|oggenc2|installedPlugins/i);
  assert.match(read('THIRD-PARTY-NOTICES.txt'),/OggVorbisEncoder 1\.2\.2/);
});

test('the stop bank contains exactly the verified Golden Hour audio and zero padding',()=>{
  const bank=fs.readFileSync(path.join(root,'Experiments/Soundtrack/Assets/match.scd'));
  const start=592+bank.readUInt32LE(584),end=start+bank.readUInt32LE(560);
  assert.equal(start,740);
  assert.equal(end,186098);
  assert.equal(bank.length,186112);
  assert.equal(require('node:crypto').createHash('sha256').update(bank.subarray(start,end)).digest('hex'),
    'ad2eca1141bf50c6d0629cc01c66316027dd214b632b01008706160bb5d064a5');
  assert.ok(bank.subarray(end).every(value=>value===0));
});
test('the public notice points to matching source and both bundled licenses',()=>{
  const notice=read('NOTICE.txt');
  const version=JSON.parse(read('Motif.json')).AssemblyVersion;
  assert.ok(notice.includes('Motif-Source-v'+version+'.zip'),'wrong source archive in NOTICE.txt');
  for(const name of ['NAudio-LICENSE.txt','OggVorbisEncoder-LICENSE.txt'])assert.ok(notice.includes(name));
});

test('manual and natural set endings cannot turn on autorun',()=>{
  for(const file of ['Motif.cs','Experiments/Soundtrack/Panel.txt','Experiments/Soundtrack/PerformanceClock.cs']){
    assert.equal(/\/(?:automove|autorun)\b(?!\s+off\b)/i.test(read(file)),false,file);
  }
});

test('shipping verification runs after the production build and travels with source',()=>{
  const gate=read('release-check.ps1');
  assert.match(gate,/File build\.ps1[\s\S]+dotnet run --project Integration\/Shipping -c Release\s+if\(\$LASTEXITCODE\)\{throw/);
  for(const file of ['Integration/Shipping/ShippingTests.cs','Integration/Shipping/Shipping.csproj','docs/maintainers/tools/Show-MotifSnapshot.ps1'])
    assert.ok(read(file).trim() && read('package.ps1').includes("'"+file+"'"),file);
  const dir='docs/maintainers/';
  for(const file of fs.readdirSync(path.join(root,dir)).filter(x=>x.endsWith('.md'))){
    assert.ok(read('package.ps1').includes("'"+dir+file+"'"),file);
    for(const [,link] of read(dir+file).matchAll(/\]\(([^)]+)\)/g))
      if(!link.startsWith('https:')) assert.ok(fs.existsSync(path.join(root,dir,link)),link);
  }
});

test('UI binding drift stops instrumentation before any outputs are written',t=>{
  const dir=fs.mkdtempSync(path.join(require('node:os').tmpdir(),'motif-bindings-'));
  t.after(()=>fs.rmSync(dir,{recursive:true,force:true}));
  const script='integration-tests.ps1', source=read('Motif.cs');
  fs.writeFileSync(path.join(dir,script),read(script));
  function validate(text,expected){
    fs.writeFileSync(path.join(dir,'Motif.cs'),text);
    const result=spawnSync('pwsh',['-NoProfile','-File',script,'-ValidateBindings'],{cwd:dir,encoding:'utf8'});
    const output=(result.stdout+result.stderr).replace(/\x1b\[[0-9;]*m/g,'').replace(/\s+/g,' ');
    assert.equal(result.status,expected?1:0,output);
    if(expected)assert.ok(output.includes(expected),output);
    assert.deepEqual(fs.readdirSync(dir).sort(),['Motif.cs',script]);
  }
  validate(source);
  validate(source.replace('if(show)Panel();',''),'expected 1 matches, found 0');
  validate(source+'\nImGui.Checkbox(','expected 60 matches, found 61');
  validate(source+'\n[assembly:','Expected one assembly header');
});
test('smoke runner compiles a separate fixture and integration rewrites only widget hooks',()=>{
  assert.doesNotMatch(read('check.ps1'),/\.Replace\(|scriptblock/i);
  assert.equal(read('integration-tests.ps1').match(/\.Replace\(/gi)?.length,1);
  assert.doesNotMatch(read('build.ps1'),/MOTIF_INTEGRATION/);
});

test('Alpha guide, checklist and diagnostic controls agree with this build',()=>{
  const version=JSON.parse(read('Motif.json')).AssemblyVersion.split('.').slice(0,3).join('.');
  assert.ok(read('Motif-In-Game-Acceptance.md').startsWith('# Motif '+version+' Alpha'));
  assert.ok(read('README.md').startsWith('# Motif '+version+' Alpha'));
  for(const text of [read('Motif.cs'),read('Motif-Wiki.md'),read('Motif-Wiki.html')]){
    for(const label of ['Refresh preview','Copy diagnostic report','Confirm clear','Keep history','Dakota F.','Genavieve D.'])
      assert.ok(text.includes(label),label);
  }
});
