// SPDX-License-Identifier: AGPL-3.0-only
// This checks that a PR includes test changes. Reviewers still assess their relevance.
const {execFileSync} = require('node:child_process');
const rules = [
  ['Windows plugin', /^(?!Tests\/|Core\/|Integration\/|harness\.txt$).*(?:\.cs|\/Panel\.txt)$/i, /^(?:Integration\/.*(?:Tests\.cs|\.txt)|harness\.txt)$/i],
  ['shared timing', /^Core\/.*\.cs$/i, /^Tests\/.*\.cs$/i],
  ['relay', /^relay\/.*\.[cm]?js$/i, /^Tests\/relay\.test\.cjs$/],
];
function missing(paths) {
  return rules.filter(([,code,test]) => paths.some(p=>code.test(p)) &&
    !paths.some(p=>test.test(p))).map(([name])=>name);
}
module.exports = missing;
if (require.main === module) {
  const [base, head] = process.argv.slice(2);
  if (![base,head].every(x=>/^[a-f0-9]{40}$/.test(x))) throw Error('Expected base and head commit IDs');
  // Treat renames as additions and deletions. Deleted tests cannot satisfy the check.
  const diff = filter => execFileSync('git',['diff','--no-renames','--name-only','-z',
    '--diff-filter='+filter,base+'...'+head,'--'],{encoding:'utf8'}).split('\0').filter(Boolean);
  const changed = diff('AMT');
  const deleted = diff('D').filter(p=>rules.some(([,code])=>code.test(p)));
  for (const name of missing([...changed,...deleted])) {
    console.error('Include new or updated tests for the '+name+' change. See CONTRIBUTING.md.');
    process.exitCode=1;
  }
}
