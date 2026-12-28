const assert = require('node:assert/strict')
const {collect, render} = require('./downloads.cjs')
const asset = (name, download_count) => ({name, download_count, state:'uploaded'})
const release = {tag_name:'v0.8.5',assets:[asset('Motif-0.8.5.0.zip',6),
  asset('Motif-Source-v0.8.5.0.zip',100),asset('Motif-0.8.6.0.zip',8)]}
async function test(){
  const pages = [[release,{...release,draft:true},{...release,assets:[]}],
    [{tag_name:'v0.12.0.1',prerelease:true,assets:[asset('Motif-0.12.0.1.zip',0)]}]]
  const rows = await collect(i=>pages[i-1],3)
  assert.deepEqual(rows,[['v0.12.0.1',0],['v0.8.5',6]])
  const result = render(rows)
  assert.equal(result.total,6)
  assert.match(result.badge,/>6</)
  assert.match(result.page,/v0.12.0.1.*\| 0 /)
  await assert.rejects(collect(()=>[]))
  await assert.rejects(collect(()=>[{...release,assets:[asset('Motif-0.8.5.0.zip',-1)]}]))
  await assert.rejects(collect(i=>{if(i===2) throw Error('offline');return [release]},1))
  console.log('Download checks passed')
}
test()
