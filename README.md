![蛋蛋鼠桌宠](docs/cover.png)

# 蛋蛋鼠桌宠

一只住在 Windows 桌面上的小仓鼠。拖一颗瓜子从它眼前跑过，它会转身、加速，够不到时还会伸爪子。玩累了，把它放进草莓窝里就能睡觉。

用 C# 和 WPF 编写。开源版默认离线运行，无需账号、麦克风或 OBS。适用于 Windows 10 / 11 x64，运行需要 .NET Framework 4.8。

## 跑起来

在安装了 .NET 8 SDK 的 Windows 电脑上下载本仓库源码并解压，或者用 Git 克隆。进入项目目录，在 PowerShell 里执行下面两行。

~~~powershell
./build.ps1
& './bin/蛋蛋鼠桌宠.exe'
~~~

编译后的程序是单文件。把它放进可写文件夹，双击即可启动。右键打开菜单，托盘图标可以找回隐藏的蛋蛋鼠。存档「鼠窝.ini」和备份「鼠窝.ini.bak」保存在程序旁，搬家前先退出桌宠。

## 今天陪它玩什么

| 玩法 | 操作 |
| --- | --- |
| 摸摸头 | 在头顶轻轻划过，试试双击和点鼻子 |
| 追瓜子 | 从小窝的罐子里拖出瓜子，等它快追上再松手 |
| 跑轮 | 爱心经过顶部亮区时点击，10 秒里收集 3 颗星 |
| 衣柜 | 试穿睡衣、恐龙装、小黄鸭等 6 套造型 |
| 仓鼠跑酷 | 单击或按空格跳跃，连按可二段跳 |
| 养成 | 完成心愿、打工、上课、探险，收集旅途明信片 |

![小窝、换装和跑酷](docs/play.png)

[完整玩法](docs/guide.md) · [反馈问题](https://github.com/BJJS012/dandan-desktop/issues)

## 开发与测试

Pet.cs 负责桌面行为，Stride.cs 控制侧身步态，Yard.cs 和 Visits.cs 管理小窝。Care.cs、Bond.cs、Errand.cs 处理养成。Runner.cs 和 Play.cs 是两款小游戏。

~~~powershell
./build.ps1 -Test -Out ./bin/qa
& ./bin/qa/proof.exe
& ./bin/qa/proof.exe --motion
& ./bin/qa/proof.exe --updates
~~~

测试会创建独立存档和预览图。建议在可交互的 Windows 桌面运行，测试期间会短暂显示窗口。

### 自托管更新

默认不连接任何更新服务器。维护者可以在独立副本中用 PowerShell 7 执行 ./Publish.ps1 -Init，生成自己的公钥文件和仅当前 Windows 用户可解密的私钥。将 Updates.cs 中的 Root 设为自己的 HTTPS 目录，以 / 结尾，重新编译。每次发布前递增文件版本末位，再用 Publish.ps1 的 -Exe、-Out 和 -Notes 生成签名清单与程序。先上传数字命名的程序，核对后再更新 latest.txt。请勿提交签名私钥、存档或本机的更新缓存。

## 许可与致谢

程序源代码按 [MIT](LICENSE) 许可开放。art/、pet.ico、演示图片、角色形象、队标及其他品牌标识不在 MIT 许可范围内，相关权利归各自权利人。再发布或商业使用这些素材前请另行取得授权，或换成自己的素材。

互动玩法参考了 [VPet](https://github.com/LorisYounger/VPet)、[DeskBuddy](https://github.com/coldhighsun/DeskBuddy) 和 [vscode-pets](https://github.com/tonybaloney/vscode-pets)。
