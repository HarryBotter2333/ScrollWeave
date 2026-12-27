const $=id=>document.getElementById(id);
let shown=[];
async function render(){
 const {inbox=[],status='等待同步'}=await chrome.storage.local.get(['inbox','status']);
 $('status').textContent=status;
 shown=inbox.filter(x=>$('filter').value==='全部'||x.platform===$('filter').value).reverse();
 $('count').textContent='当前 '+shown.length+' 条 · 总计 '+inbox.length+' 条';
 $('items').replaceChildren();
 for(const row of shown.slice(0,200)){
   const a=document.createElement('a');a.textContent=row.platform+' / '+row.category;a.href=row.url;a.target='_blank';a.rel='noopener noreferrer';
   const line=document.createElement('article');line.append(a,'\n'+row.text);$('items').append(line);
 }
}
async function toggle(start){
 try{
   const [tab]=await chrome.tabs.query({active:true,currentWindow:true});
   const action=start?{files:['reader.js','watch.js']}:{func:()=>{globalThis.swStop?.();return '本页已停止'}};
   const [reply]=await chrome.scripting.executeScript({target:{tabId:tab.id},...action});
   $('note').textContent=reply.result;
 }catch(e){$('note').textContent='请在作品详情页打开扩展。'+e.message;}
}
$('go').onclick=()=>toggle(true);$('stop').onclick=()=>toggle(false);
$('sync').onclick=async()=>{await chrome.runtime.sendMessage({kind:'sync'});render();};
$('filter').onchange=render;chrome.storage.onChanged.addListener(render);
$('csv').onclick=()=>{
 const quote=v=>'"'+String(v).replace(/^[\s]*[=+\-@]/,x=>"'"+x).replaceAll('"','""')+'"';
 const csv=[['采集时间','来源','类型','内容','链接'],...shown.map(x=>[x.at,x.platform,x.category,x.text,x.url])].map(a=>a.map(quote).join(',')).join('\r\n');
 const a=document.createElement('a');a.href=URL.createObjectURL(new Blob(['\ufeff'+csv],{type:'text/csv;charset=utf-8'}));a.download='ScrollWeave-feedback.csv';a.click();setTimeout(()=>URL.revokeObjectURL(a.href),2000);
};
$('clear').onclick=()=>{if(confirm('清空所有平台的本地记录？同步进度会保留。'))chrome.storage.local.set({inbox:[]});};
render();
