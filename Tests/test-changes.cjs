// SPDX-License-Identifier: AGPL-3.0-only
const test = require('node:test');
const assert = require('node:assert/strict');
const missing = require('../.github/test-changes.cjs');
test('only the executed relay test satisfies a relay change',()=>{
  assert.deepEqual(missing(['relay/relay.cjs','Tests/unrelated.test.js']),['relay']);
  assert.deepEqual(missing(['relay/relay.cjs','Tests/relay.test.cjs']),[]);
});
test('documentation and tests can change alone',()=>assert.deepEqual(missing(['BUILD.md','Integration/Journey.txt','Tests/TimingTests.cs']),[]));
test('a new plugin file needs Windows coverage',()=>assert.deepEqual(missing(['Studio/Editor.cs','Tests/TimingTests.cs']),['Windows plugin']));
test('existing components each require their own tests',()=>assert.deepEqual(missing(['Motif.cs','Core/Timing.cs','relay/relay.cjs','Integration/Boundary.txt']),['shared timing','relay']));
test('accept all three suites',()=>assert.deepEqual(missing(['Motif.cs','Core/Timing.cs','relay/relay.cjs','Integration/SmokeTests.cs','Tests/TimingTests.cs','Tests/relay.test.cjs']),[]));
test('changing a project file alone is insufficient',()=>assert.deepEqual(missing(['Motif.cs','Integration/Integration.csproj']),['Windows plugin']));
test('raw branch inventory reconciles unlisted offsets and rejects mismatched reports',t=>{
  const fs=require('node:fs'), path=require('node:path');
  const dir=fs.mkdtempSync(path.join(require('node:os').tmpdir(),'motif-coverage-'));
  t.after(()=>fs.rmSync(dir,{recursive:true,force:true}));
  fs.copyFileSync(path.resolve(__dirname,'../coverage-summary.ps1'),path.join(dir,'coverage-summary.ps1'));
  fs.writeFileSync(path.join(dir,'coverage.cobertura.xml'),
    '<coverage lines-valid="1" lines-covered="1" branches-valid="2" branches-covered="1"><packages><package><classes><class filename="Instrumented.cs" name="Sample"><methods><method name="Run"><lines><line number="8" hits="1"/></lines></method></methods></class></classes></package></packages></coverage>');
  const branch={Line:8,Offset:6,EndOffset:18,Hits:0,Path:1};
  const write=()=>fs.writeFileSync(path.join(dir,'coverage.json'),JSON.stringify({
    module:{'Instrumented.cs':{Sample:{'void Sample::Run()':{Lines:{8:1},Branches:[branch,{...branch,Hits:1,Path:0}]}}}}
  }));
  const run=()=>require('node:child_process').spawnSync('pwsh',['-NoProfile','-File','coverage-summary.ps1','-Report','coverage.cobertura.xml'],{cwd:dir,encoding:'utf8'});
  write();
  const result=run();
  assert.equal(result.status,0,result.stderr);
  assert.match(fs.readFileSync(path.join(dir,'Motif-Coverage-Gaps.html'),'utf8'),/Line 8, IL 6 to 18, path 1/);
  branch.Hits=1;
  write();
  assert.notEqual(run().status,0);
});

test('shipping panel edits need Windows tests',()=>{
 const path='Experiments/Soundtrack/Panel.txt';
 assert.deepEqual(missing([path]),['Windows plugin']);
 assert.deepEqual(missing([path,'Integration/Shipping/ShippingTests.cs']),[]);
});
