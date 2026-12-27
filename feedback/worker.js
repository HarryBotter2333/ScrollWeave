importScripts('reader.js');
const repo='HarryBotter2333/ScrollWeave';
let queue=Promise.resolve();
function store(rows){
  const update=queue.then(async()=>{
    const {inbox=[]}=await chrome.storage.local.get('inbox');
    const map=new Map(inbox.map(x=>[x.key,x]));
    for(const row of rows)map.set(row.key,row);
    const result=[...map.values()];
    if(result.length>4500)throw Error('请先导出并清空收件箱');
    await chrome.storage.local.set({inbox:result});
  });
  queue=update.catch(()=>{}); return update;
}
function make(platform,url,text,id){
  const category=/失败|崩溃|错位|闪退|重复|黑屏|漏行|bug|无法/i.test(text)?'故障':
    /希望|建议|能否|支持|功能|feature/i.test(text)?'建议':'其他';
  return {platform,url,text,category,at:new Date().toISOString(),key:id||url+'\n'+text};
}
async function github(){
 const started=new Date().toISOString();
 const {since}=await chrome.storage.local.get('since');
 for(const path of ['issues','issues/comments']){
   let page=1;
   for(;;page++){
     const url=new URL('https://api.github.com/repos/'+repo+'/'+path);
     url.searchParams.set('per_page',100);url.searchParams.set('page',page);
     if(path==='issues')url.searchParams.set('state','all');
     if(since)url.searchParams.set('since',since);
     const res=await fetch(url,{credentials:'omit',redirect:'error',signal:AbortSignal.timeout(18000)});
     if(!res.ok)throw Error('GitHub HTTP '+res.status);
     const list=await res.json();
     await store(list.filter(x=>!x.pull_request&&!x.html_url.includes('/pull/')).map(x=>
       make('GitHub',x.html_url,((x.title?x.title+'\n':'')+(x.body||'')).slice(0,3000),path+x.id)));
     if(list.length<100)break;
     if(page===20)throw Error('单次同步超过 2000 条，请缩小时间范围');
   }
 }
 await chrome.storage.local.set({since:started,status:'最近同步 '+new Date().toLocaleString()});
}
let sync;
function refresh(){
 if(!sync)sync=github().catch(e=>chrome.storage.local.set({status:'同步失败 · '+e.message})).finally(()=>{sync=null});
 return sync;
}
chrome.runtime.onMessage.addListener((m,s,respond)=>{
 const site=s.tab?.url && target(s.tab.url);
 let action;
 if(m.kind==='rows' && site && site.url===m.url && Array.isArray(m.texts)){
   action=store(m.texts.map(t=>make(site.platform,site.url,t.slice(0,2000))));
 }else if(m.kind==='sync' && !s.tab)action=refresh();
 else return false;
 action.then(()=>respond(true),async e=>{await chrome.storage.local.set({status:e.message});respond(false);});
 return true;
});
chrome.alarms.onAlarm.addListener(a=>{if(a.name==='github')refresh();});
async function setup(){
 if(!(await chrome.alarms.get('github')))await chrome.alarms.create('github',{periodInMinutes:30});
 await refresh();
}
chrome.runtime.onInstalled.addListener(setup);
chrome.runtime.onStartup.addListener(setup);
