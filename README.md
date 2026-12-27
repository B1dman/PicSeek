# 拾图 · PicSeek

记得原话，就用「文字」搜南门集合。照片里没字，切到「描述」输入一杯咖啡，看看排在前面的照片。两种搜索都在本机完成。

我是计算机在读研究生铃亿01。这个小工具来自大家在评论区提到的找图烦恼，欢迎私信分享你遇到的日常小问题。

[下载 Windows x64 便携版](https://github.com/B1dman/PicSeek/releases/latest/download/PicSeek-Windows-x64.zip) · [校验值](https://github.com/B1dman/PicSeek/releases/latest/download/SHA256SUMS.txt)

![搜索示例，使用模拟数据](docs/preview.png)

## 第一次使用

1. Windows 10/11 x64，需 .NET Framework 4.8。将 ZIP **完整解压**到自己可写、仅本人使用的本地目录，双击 PicSeek.exe，保留旁边的 runtime、model 和 read.py。无需管理员权限。若启动识别失败，请检查系统是否有微软 Visual C++ 2015–2022 x64 运行库。
2. 点右上角「搜索范围」，可反复添加本地目录或移动磁盘，自动包含子目录。用「排除文件夹」跳过私密内容，排除优先。列表超过五行时用滚轮浏览。点「保存并扫描」。
3. 首次识别需要时间，建议从截图目录开始。可停止扫描，之后点刷新继续。下次启动或点击刷新时按路径、修改时间和大小复用已有结果，新增或改动的图片需要重新识别。
4. 点「文字」或按 Ctrl + 1，输入图片中同一行的连续文字。上下键或滚轮选图，单击预览打开图片，回车在资源管理器中定位。Esc 最小化，Ctrl + Alt + F 唤起，快捷键被占用时可从任务栏进入。

![搜索范围](docs/scope.png)

5. 点「描述」或按 Ctrl + 2，用简短的中文描述画面。两种模式各自记住本次输入。描述会按相似度列出最多 30 张候选，即使没有符合描述的照片也可能返回近似结果。可试着补充物体、颜色或场景。

![按描述搜索，使用无文字的咖啡照片](docs/description.png)

## 升级与 WebP

从 1.x 升级时，先退出旧版，把新版解压到新的可写文件夹。若想保留范围和已有索引，请在同一台电脑上用同一 Windows 账户，将旧版旁的 scope.dat 和 index.dat 复制到新版 PicSeek.exe 同级目录。启动后会保留未修改图片的文字结果，首次补建画面索引，完成后可直接在两个模式间切换。新索引请勿交给旧版读取。原图无需转格式，内置预览无需安装系统 WebP 插件。点击预览打开原图仍需系统关联的看图软件。

![WebP 搜索与高亮，模拟数据](docs/webp.png)

## 隐私与限制

- 不上传图片，不申请提权。仅扫描选定的本地范围，跳过无权限、系统属性、离线文件和重解析点。移动硬盘换盘符后请重新核对范围。不要给不受信任的目录开放写权限。
- 支持 WebP、JPG、JPEG、PNG、BMP。静态 WebP 支持有损、无损和透明背景，透明部分以白底显示。动态 WebP 仅识别、预览首帧。每张最多 64 MiB、4000 万像素。文字识别可能漏字，混排时黄色标记的位置是估算值。搜不到时可缩短关键词。文字模式不跨行。描述模式按整体画面检索，无法确认人物身份。
- 范围 scope.dat 和包含路径、文字、位置和画面特征的 index.dat 留在程序旁，使用 Windows 当前用户 DPAPI 加密。相同用户身份运行的程序仍可能访问。不要将使用过的程序目录分享给其他人。
- 「搜索范围 → 清除索引」保留已保存的目录，下次启动将重建。要停止自动重建，请移除全部包含项并保存。关闭后删除这两个文件及可能残留的 .new 可同时重置范围。卸载只需关闭并删除解压出的专用目录，原图不受影响。

内置模型会增加下载体积和首次索引耗时。图像特征每张约 2 KiB，另有文字与路径开销。首次建议选小目录，等待画面索引完成。

## 从源码构建

在干净工作目录准备官方 Windows x64 Python 3.12 嵌入式发行版，以及独立的依赖目录。用同版本标准 Python 在隔离环境里安装依赖。路径请替换为自己的路径。

```powershell
python -m pip install --only-binary=:all: -r requirements.txt --target ..\packages
$src = "https://huggingface.co/Xenova/chinese-clip-vit-base-patch16/resolve/f26904860903e70e050b8f48255e5f48401816e9"
New-Item -ItemType Directory -Force ..\model
curl.exe -fL "$src/onnx/model_quantized.onnx" -o ..\model\model_quantized.onnx
curl.exe -fL "$src/vocab.txt" -o ..\model\vocab.txt
.\build.ps1 -Embed ..\python-embed -Packages ..\packages -ModelDir ..\model -Package
```

构建脚本调用系统 .NET Framework 编译器，在本地交互式桌面运行模拟图库测试，导出截图，再生成 dist 内的便携包和校验值。打包前确保 build、dist 目录为空，依赖目录不含无关文件。

项目代码采用 MIT 许可。第三方组件及模型沿用各自许可，详见 NOTICE.txt 和随包文件。
