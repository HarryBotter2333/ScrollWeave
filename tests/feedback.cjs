const assert=require('node:assert/strict'),vm=require('node:vm'),fs=require('node:fs');
const {target,scanPage}=require('../feedback/reader.js');
const fake=txt=>({innerText:txt,getClientRects:()=>[{}]});
for(const [name,path,selector] of [
 ['B站','www.bilibili.com/video/BV1abc','#contents'],
 ['小红书','www.xiaohongshu.com/explore/abcdef','.comment-item .content .note-text'],
 ['抖音','www.douyin.com/video/123','[data-e2e="comment-item"]'],
 ['快手','www.kuaishou.com/short-video/aa111','.comment-item .comment-content']
]){
 const site=target('https://'+path+'?token=removed');
 assert.equal(site.url,'https://'+path);assert.equal(site.platform,name);
 const root={querySelectorAll:q=>q.includes(selector)?[fake('  希望支持  '),fake('希望支持')]:[]};
 const doc=name==='B站'?{querySelectorAll:q=>q==='*'?[{shadowRoot:root}]:[]}:root;
 assert.deepEqual(scanPage(doc,site),['希望支持']);
}
for(const url of ['https://www.douyin.com/im','https://www.bilibili.com.evil.invalid/video/BV123','https://www.xiaohongshu.com/user/profile/abc'])assert.equal(target(url),null);
const on={addListener(){}},state={};let calls=0;
const ctx=vm.createContext({target,importScripts(){},URL,AbortSignal,chrome:{alarms:{onAlarm:on},runtime:{onMessage:on,onInstalled:on,onStartup:on},storage:{local:{get:async()=>state,set:async v=>Object.assign(state,v)}}},
fetch:async url=>{
 calls++;
 const comment=url.pathname.endsWith('/comments');
 return {ok:true,json:async()=>[{id:1,html_url:'https://github.com/test/sw/issues/1',body:comment?'闪退':'建议支持'}, {id:2,html_url:'https://github.com/test/sw/pull/2',body:'ignored'}]};
}});
vm.runInContext(fs.readFileSync(__dirname+'/../feedback/worker.js','utf8'),ctx);
(async()=>{
 await ctx.github();await ctx.github();assert.equal(calls,4);
 assert.equal(state.inbox.length,2);assert.deepEqual(Array.from(state.inbox,x=>x.category),['建议','故障']);
 const cursor=state.since;ctx.fetch=async()=>({ok:false,status:403});
 await ctx.refresh();assert.equal(state.since,cursor);assert.match(state.status,/403/);
 console.log('PASS four simulated sources, URL filtering, GitHub deduplication, cursor and failure');
})().catch(e=>{console.error(e);process.exitCode=1});
