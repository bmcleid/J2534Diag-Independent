import subprocess as sp,json,collections,xml.etree.ElementTree as ET
from pathlib import Path
import tempfile,os
repo=Path(__file__).resolve().parents[2]
out=Path(tempfile.mkdtemp(prefix='j2534-integration-'))
pinned=json.loads((Path(__file__).parent/'J2534DIAG_INTEGRATION_ANALYSIS_2026-11-30.json').read_text())
def g(*args,ok=True):
 p=sp.run(['git',*args],cwd=repo,text=True,stdout=sp.PIPE,stderr=sp.PIPE)
 if ok and p.returncode:raise RuntimeError((args,p.returncode,p.stderr))
 return p.stdout.strip() if ok else p
tip=pinned['tip'];master=pinned['master'];accepted=pinned['accepted']
prs=[{'number':p['number'],'title':p['title'],'head':{'ref':p['head_ref'],'sha':p['head']},'base':{'ref':p['base_ref'],'sha':p['base']}} for p in pinned['prs']]
def category(p):
 if p.startswith('preserved-builds/'):return 'preserved-build'
 if p.startswith('Tests/'):return 'test'
 if p.startswith('.github/') or p.startswith('tools/'):return 'automation'
 if p.endswith('.md') or p.startswith('docs/'):return 'documentation'
 return 'runtime-config-assets'
results=[];overlap=collections.defaultdict(list)
for pr in sorted(prs,key=lambda x:x['number']):
 head=pr['head']['sha'];base=pr['base']['sha'];mb=g('merge-base',base,head)
 paths=g('diff','--name-only',mb,head).splitlines()
 absent=g('rev-list',head,'--not',tip).splitlines()
 absent_details=[]
 for c in absent:
  ps=g('diff-tree','--root','--no-commit-id','--name-only','-r',c).splitlines()
  absent_details.append({'sha':c,'subject':g('show','-s','--format=%s',c),'paths':ps})
 for p in paths:overlap[p].append(pr['number'])
 result={'number':pr['number'],'title':pr['title'],'head_ref':pr['head']['ref'],'head':head,'base_ref':pr['base']['ref'],'base':base,'merge_base':mb,'base_is_ancestor':g('merge-base','--is-ancestor',base,head,ok=False).returncode==0,'head_is_in_preview':g('merge-base','--is-ancestor',head,tip,ok=False).returncode==0,'changed_files':paths,'categories':dict(collections.Counter(category(p) for p in paths)),'commits_absent_preview':absent_details}
 results.append(result)
tree=g('merge-tree','--write-tree',master,tip,ok=False)
(out/'merge-tree.txt').write_text(tree.stdout+tree.stderr)
candidate=tree.stdout.splitlines()[0]
def entries(ref):
 return {p:(mode,typ,sha) for line in g('ls-tree','-r',ref).splitlines() for meta,p in [line.split('\t',1)] for mode,typ,sha in [meta.split()]}
et=entries(tip);em=entries(master);ec=entries(candidate);ea=entries(accepted)
runtimepaths=sorted(p for p in set(ec)|set(ea) if category(p)=='runtime-config-assets')
runtime_diffs=[p for p in runtimepaths if ec.get(p)!=ea.get(p)]
ns={'m':'http://schemas.microsoft.com/developer/msbuild/2003'}
project=ET.fromstring(g('show',tip+':J2534Diag.csproj'))
items=[]
for el in project.iter():
 if el.tag.split('}')[-1] in ('Compile','EmbeddedResource','None','Content') and 'Include' in el.attrib:items.append(el.attrib['Include'].replace('\\','/'))
missing=[p for p in items if p not in et];duplicate=[p for p,n in collections.Counter(items).items() if n>1]
cs_included={el.attrib['Include'].replace('\\','/') for el in project.findall('.//m:Compile',ns)}
unlisted=[p for p in et if p.endswith('.cs') and not p.startswith(('Tests/','packages/')) and p not in cs_included]
summary={'tip':tip,'master':master,'accepted':accepted,'common_ancestor':g('merge-base',master,tip),'divergence':g('rev-list','--left-right','--count',master+'...'+tip),'merge_exit':tree.returncode,'prospective_conflicted_tree':candidate,'runtime_config_assets_differ_from_accepted':runtime_diffs,'project_item_count':len(items),'compile_item_count':len(cs_included),'missing_project_items':missing,'duplicate_project_items':duplicate,'unlisted_non_test_cs':unlisted,'preserved_master_entries':sum(p.startswith('preserved-builds/') for p in em),'preserved_all_unchanged':all(ec.get(p)==v for p,v in em.items() if p.startswith('preserved-builds/')),'prs':results,'overlap':{p:v for p,v in overlap.items() if len(v)>1}}
(out/'analysis.json').write_text(json.dumps(summary,indent=2)+'\n')
print(json.dumps({k:v for k,v in summary.items() if k not in ('prs','overlap')},indent=2))
print('PR ancestry/absent commits:')
for r in results:print(r['number'],r['head_is_in_preview'],len(r['changed_files']),[(x['sha'][:8],x['subject'],x['paths']) for x in r['commits_absent_preview']])
print('Top overlap:',sorted(summary['overlap'].items(),key=lambda x:-len(x[1]))[:12])

# Resolve only the document in an alternate index; never update branch refs.
master_doc=g('show',master+':docs/BUILD_PRESERVATION.md')
feature_doc=g('show',tip+':docs/BUILD_PRESERVATION.md')
assert master_doc.startswith(feature_doc)
blob=g('rev-parse',master+':docs/BUILD_PRESERVATION.md')
env=dict(os.environ,GIT_INDEX_FILE=str(out/'candidate.index'))
for args in [('read-tree',candidate),('update-index','--cacheinfo','100644,'+blob+',docs/BUILD_PRESERVATION.md')]:
 subprocess_result=sp.run(['git',*args],cwd=repo,env=env,text=True,capture_output=True)
 assert subprocess_result.returncode==0,subprocess_result.stderr
resolved=sp.check_output(['git','write-tree'],cwd=repo,env=env,text=True).strip()
assert resolved==pinned['resolved_tree'],(resolved,pinned['resolved_tree'])
assert not g('diff','--name-only',accepted,resolved,'--','*.cs','*.csproj','*.config','*.resx','*.sln','Assets')
assert not missing and not duplicate and not unlisted
for project_path in (repo/'Tests').glob('**/*.csproj'):
 for item in ET.parse(project_path).getroot().iter():
  if item.tag.split('}')[-1]=='Compile' and 'Include' in item.attrib:
   name=item.attrib['Include'].replace(chr(92),'/')
   if '$(' not in name and '*' not in name:assert (project_path.parent/name).exists(),(project_path,name)
resolved_entries=entries(resolved)
assert all(resolved_entries.get(p)==v for p,v in em.items() if p.startswith('preserved-builds/'))
print('PASS pinned resolved tree, project/test inputs, runtime equivalence and retained preservation files',resolved)
print('Audit output:',out)
