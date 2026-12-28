// SPDX-License-Identifier: AGPL-3.0-only
const fs = require('node:fs')
const repo = 'WholeHorizon/Motif'
async function collect(load, size=100){
  const rows = new Map()
  for(let i=1;;i++){
    const batch = await load(i)
    if(!Array.isArray(batch)) throw Error('Invalid release data')
    for(const {tag_name:tag,draft,assets} of batch){
      if(draft || !/^v\d+\.\d+\.\d+(\.\d+)?$/.test(tag)) continue
      const version = tag.slice(1)+(tag.split('.').length===3?'.0':'')
      const zip = assets.find(a=>a.name==='Motif-'+version+'.zip' && a.state==='uploaded')
      if(!zip) continue
      if(!Number.isSafeInteger(zip.download_count)||zip.download_count<0) throw Error('Invalid count')
      rows.set(tag,zip.download_count)
    }
    if(batch.length<size) break
  }
  if(!rows.size) throw Error('No plugin assets found')
  return [...rows].sort(([a],[b])=>b.localeCompare(a,'en',{numeric:true}))
}
function render(rows){
  const total = rows.reduce((sum,[,n])=>sum+n,0)
  const peak = Math.max(1,...rows.map(r=>r[1]))
  const page = [
    '# Motif downloads','',
    'Snapshot · '+new Date().toISOString().slice(0,10)+' UTC · [Latest reports](https://github.com/'+repo+'/actions/workflows/downloads.yml)','',
    '**'+total+' plugin ZIP downloads** across '+rows.length+' tracked releases.','',
    'GitHub counts downloads, including updates, retries and tests. Each bar is relative to the most downloaded version.','',
    '| Release | Downloads | Relative volume |','|:---|---:|:---|',
    ...rows.map(([tag,n])=>'| ['+tag+'](https://github.com/'+repo+'/releases/tag/'+tag+') | '+n+' | '+'▰'.repeat(Math.round(n/peak*16))+' |'),
    '', 'Only published GitHub Release plugin ZIPs count. Source archives and direct raw file downloads (including Alpha 0.12.0.0) are outside this report.','',
    '[Check refresh history](https://github.com/'+repo+'/actions/workflows/downloads.yml) · [Back to Motif](https://github.com/WholeHorizon/Motif)',''
  ].join('\n')
  const badge = `<svg xmlns="http://www.w3.org/2000/svg" width="178" height="22" role="img" aria-label="Plugin downloads: ${total}">
  <rect width="178" height="22" rx="5" fill="#302943"/>
  <path fill="#7ce6cf" d="M116 0h57q5 0 5 5v12q0 5-5 5h-57z"/>
  <g font-family="Verdana,sans-serif" font-size="11" text-anchor="middle">
    <text x="58" y="15" fill="white">downloads snapshot</text>
    <text x="147" y="15" fill="#201933" font-weight="bold">${total}</text>
  </g>
</svg>\n`
  return {total,page,badge}
}
async function refresh(load){
  const {page,badge,total} = render(await collect(load))
  fs.writeFileSync('DOWNLOADS.md',page)
  fs.writeFileSync('.github/downloads.svg',badge)
  console.log(total+' plugin downloads')
}
module.exports = {collect,render,refresh}
if(require.main===module) refresh(async i=>{
  const headers = process.env.GITHUB_TOKEN ? {Authorization:'Bearer '+process.env.GITHUB_TOKEN} : {}
  const response = await fetch('https://api.github.com/repos/'+repo+'/releases?per_page=100&page='+i,{headers})
  if(!response.ok) throw Error('GitHub HTTP '+response.status)
  return response.json()
})
