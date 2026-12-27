# ScrollWeave · 长截图

把一篇长攻略、一段文档或连续截图拼成一张 PNG。Windows 便携版，免费，MIT 开源。桌面截图工具不联网，反馈收件箱是独立的可选扩展。

[下载 Windows 版](https://github.com/HarryBotter2333/ScrollWeave/releases/latest/download/ScrollWeave-Windows.zip) · [24 秒演示](https://github.com/HarryBotter2333/ScrollWeave/releases/latest/download/ScrollWeave-24s.mp4) · [反馈问题](https://github.com/HarryBotter2333/ScrollWeave/issues/new/choose)

![ScrollWeave 拼接 7 张截图后的真实预览](docs/preview.png)

## 30 秒上手

1. 解压后打开 ScrollWeave.exe。初版没有代码签名。也可以运行 build.cmd 自行编译。
2. 打开要截的内容，回到软件按 F2。拖框只选滚动正文，避开固定栏、动态广告、滚动条和桌面通知。
3. 松开后等绿色边框出现，将指针留在框内，慢慢向下滚，每次保留约半屏。按 Enter 完成，Esc 取消。采集时这两个按键专用于截图。
4. 点“原始尺寸”检查接缝和末尾，再按 Ctrl+S 保存 PNG，或复制到剪贴板。

**橙框**表示当前画面没有可靠匹配。请慢慢往回滚到上一次绿框附近，再小幅下滚。若直接结束，只保留已匹配部分。滚动过程中不要切换窗口或移动被截区域。程序捕获的是框内可见像素，覆盖在上面的其他窗口也可能入图。

**已有截图**可以批量导入。按文件名升序读取，例如 01.png、02.png、03.png。请使用同尺寸、无固定边栏的图片，保留约一半重叠，优先选择 PNG。识别不出接缝会提示文件名。[查看示例长图](docs/example.png)

## 适用范围

- 面向 Windows 10/11，依赖系统 .NET Framework 4.8。使用 WinForms 和 GDI。建议桌面可用宽度至少 920 像素。
- 只支持向下手动滚动。页面高度只有一屏时也能保存普通截图。暂不支持横向、视频、受保护画面和自动翻页。
- 每帧取样后比较竖向位移，要求至少四分之一重叠。大块留白、规律性重复、动态内容和固定元素都可能导致拒绝或错误匹配。导出前请检查。
- 单帧最小 100 × 100，最大 10000 × 20000，成图上限 60000 像素高或 5000 万像素，以先达到者为准。实际还受内存、剪贴板及查看器限制。
- 工具只在框选时使用全屏快照作为临时蒙层。截图留在内存中，保存及复制均由用户触发。剪贴板如何同步由系统设置决定。

## 开发与测试

在 Windows 中运行 `build.cmd` 生成 `bin\ScrollWeave.exe`。没有第三方运行库。装有 Node.js 22 或更高版本时可运行 `build.cmd test`，包括像素比对、重复与逆序帧、尺寸冲突、四个平台的模拟读取和 GitHub 模拟同步。

## 维护者如何收集反馈

普通用户只需要截图程序。维护者可在 Chrome 或 Edge 扩展管理页开启开发者模式，选择“加载已解压的扩展程序”，选中源码中的 `feedback` 文件夹或解压后的独立扩展文件夹。

| 来源 | 操作与范围 |
| --- | --- |
| GitHub | 安装和浏览器启动时同步，之后约每 30 分钟读取本仓库公开 Issues 与评论。排除 PR，可点“同步 GitHub”重试。 |
| B 站 | 打开 www.bilibili.com/video/BV… 的单个视频。 |
| 抖音 | 打开 www.douyin.com/video/数字ID 的作品详情。 |
| 小红书 | 打开 www.xiaohongshu.com/explore/笔记ID 的笔记详情。 |
| 快手 | 打开 www.kuaishou.com/short-video/作品ID 的作品详情。 |

后四项需要在有权查看和收集的作品页点“收集本页”。每 4.5 秒检查已加载的评论，滚动展开更多评论后继续读取。按“停止本页”、关闭、刷新或离开当前作品会停止。不会代登录、自动翻页或绕过访问限制。各站适配为实验功能，仅验证过模拟结构，页面改版可能漏采或包含额外文字。请用已知评论核对计数。零条不等于没有反馈。

数据仅存于当前浏览器扩展的本地存储。只记录来源、去掉查询参数的链接、采集时间、分类及文本，不单独提取账号。评论正文可能包含个人信息，请按需保留并在分享前脱敏。按关键词区分故障、建议、其他。GitHub 按记录 ID 更新，平台评论按同作品相同文本合并，可能合并不同人的相同留言。不跟踪删除。界面显示最近 200 条，可按平台导出全部筛选结果为 CSV。上限 4500 条或浏览器存储配额，先导出再清空，清空会保留 GitHub 同步进度。

GitHub 接入说明参见 [Issues](https://docs.github.com/en/rest/issues/issues#list-repository-issues) 和 [评论](https://docs.github.com/en/rest/issues/comments#list-issue-comments-for-a-repository)。欢迎提交脱敏的复现步骤、改进建议或代码。

## 许可

[MIT License](LICENSE)
