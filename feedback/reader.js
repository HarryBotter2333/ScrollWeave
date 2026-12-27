// Inject only after the maintainer explicitly clicks Start on a work page.
function target(url) {
  const u=new URL(url);
  if(u.protocol!=='https:')return null;
  const rules=[
    ['B站','www.bilibili.com',/^\/video\/(?:BV[A-Za-z0-9]+|av\d+)/,
     'bili-comment-renderer #content, bili-rich-text #contents, .reply-content, .reply-item .text, .sub-reply-item .reply-content'],
    ['抖音','www.douyin.com',/^\/video\/\d+/,
     '[data-e2e="comment-item"] [data-e2e="comment-level-1"], [data-e2e="comment-item"] [data-e2e="comment-level-2"], [data-e2e="comment-item"] .comment-content'],
    ['小红书','www.xiaohongshu.com',/^\/(?:explore|discovery\/item)\/[A-Za-z0-9]+/,
     '.comment-item .content .note-text, .comment-inner-container .content .note-text'],
    ['快手','www.kuaishou.com',/^\/short-video\/[A-Za-z0-9_-]+/,
     '.comment-item .comment-content, .comment-list .comment-text, .comment-item .comment-detail, .comment-item .comment-content-text']
  ];
  for(const [platform,host,path,selector] of rules) {
    const match=u.pathname.match(path);
    if(host===u.hostname && match && [match[0],match[0]+'/'].includes(u.pathname))
      return {platform,selector,url:u.origin+match[0]};
  }
  return null;
}
function scanPage(doc,site) {
  const seen=new Set(), roots=[doc];
  for(const root of roots) {
    let selector=site.selector;
    if(site.platform==='B站' && root.host?.localName==='bili-rich-text'){
      let parent=root.host, inside=false;
      while(parent){
        if(/^bili-comment(?:-reply)?-renderer$/.test(parent.localName))inside=true;
        parent=parent.getRootNode().host;
      }
      if(inside)selector+=', #contents';
    }
    for(const el of root.querySelectorAll(selector)){
      const s=(el.innerText||el.textContent||'').trim().replace(/\s+/g,' ').slice(0,2000);
      if(s && el.getClientRects().length) seen.add(s);
    }
    if(site.platform==='B站') for(const el of root.querySelectorAll('*')) if(el.shadowRoot)roots.push(el.shadowRoot);
  }
  return [...seen];
}
if(typeof module!=='undefined')module.exports={target,scanPage};
