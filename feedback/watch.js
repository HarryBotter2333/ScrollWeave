(()=>{
 const site=target(location.href);
 if(!site) return '请打开支持的单条作品链接';
 if(globalThis.swStop)globalThis.swStop();
 let last='',busy=false;
 const stop=()=>{clearInterval(id);globalThis.swStop=null;};
 async function run(){
   if(busy)return;
   if(!chrome.runtime?.id || target(location.href)?.url!==site.url){stop();return;}
   busy=true;
   try{
     const texts=scanPage(document,site);
     const fingerprint=JSON.stringify(texts);
     if(fingerprint!==last){
       await chrome.runtime.sendMessage({kind:'rows',url:site.url,texts});
       last=fingerprint;
     }
   } catch(e){console.warn('ScrollWeave',e.message);}
   finally{busy=false;}
 }
 const id=setInterval(run,4500);globalThis.swStop=stop;run();
 return site.platform+' 已开启。保持此页打开，滚动加载更多评论。';
})()
