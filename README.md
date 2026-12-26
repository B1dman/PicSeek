# 拾图 · PicSeek

只记得截图里写着「南门集合」？输入这四个字，找到当时的通知，顺便看清集合时间。

我是计算机在读研究生铃亿01。这个小工具来自大家在评论区提到的找图烦恼，欢迎私信分享你遇到的日常小问题。

[下载 Windows x64 便携版](https://github.com/B1dman/PicSeek/releases/latest/download/PicSeek-Windows-x64.zip) · [校验值](https://github.com/B1dman/PicSeek/releases/latest/download/SHA256SUMS.txt)

![搜索示例，使用模拟数据](docs/preview.png)

## 第一次使用

1. Windows 10/11 x64，需 .NET Framework 4.8。将 ZIP **完整解压**到自己可写、仅本人使用的本地目录，双击 PicSeek.exe，保留旁边的 runtime 和 read.py。无需管理员权限。若启动识别失败，请检查系统是否有微软 Visual C++ 2015–2022 x64 运行库。
2. 点右上角「搜索范围」，可反复添加本地目录或移动磁盘，自动包含子目录。用「排除文件夹」跳过私密内容，排除优先。列表超过五行时用滚轮浏览。点「保存并扫描」。
3. 首次识别需要时间，建议从截图目录开始。可停止扫描，之后点刷新继续。下次启动或点击刷新时按路径、修改时间和大小复用已有结果，新增或改动的图片需要重新识别。
4. 输入图片中同一行的连续文字。上下键或滚轮选图，单击预览打开图片，回车在资源管理器中定位。Esc 最小化，Ctrl + Alt + F 唤起，快捷键被占用时可从任务栏进入。

![搜索范围](docs/scope.png)

## 隐私与限制

- 不上传图片，不申请提权。仅扫描选定的本地范围，跳过无权限、系统属性、离线文件和重解析点。移动硬盘换盘符后请重新核对范围。不要给不受信任的目录开放写权限。
- 支持 JPG、JPEG、PNG、BMP。每张最多 64 MiB、4000 万像素。文字识别可能漏字，混排时黄色标记的位置是估算值。搜不到时可缩短关键词。暂不支持按物体、人物或跨行句子搜索。
- 范围 scope.dat 和包含路径、文字、位置的 index.dat 留在程序旁，使用 Windows 当前用户 DPAPI 加密。相同用户身份运行的程序仍可能访问。不要将使用过的程序目录分享给其他人。
- 「搜索范围 → 清除索引」保留已保存的目录，下次启动将重建。要停止自动重建，请移除全部包含项并保存。关闭后删除这两个文件及可能残留的 .new 可同时重置范围。卸载只需关闭并删除解压出的专用目录，原图不受影响。

## 从源码构建

在干净工作目录准备官方 Windows x64 Python 3.12 嵌入式发行版，以及独立的依赖目录。用同版本标准 Python 在隔离环境里安装依赖。路径请替换为自己的路径。

```powershell
python -m pip install --only-binary=:all: -r requirements.txt --target ..\packages
.\build.ps1 -Embed ..\python-embed -Packages ..\packages -Package
```

构建脚本调用系统 .NET Framework 编译器，在本地交互式桌面运行模拟图库测试，导出截图，再生成 dist 内的便携包和校验值。打包前确保 build、dist 目录为空，依赖目录不含无关文件。

项目代码采用 MIT 许可。第三方组件及模型沿用各自许可，详见 NOTICE.txt 和随包文件。
