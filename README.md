# Read Only Segmentation Virtual File System

将一些首尾相接的二进制文件以零复制的形式映射为多个单独的文件。默认服务挂载在`P:`盘

## NuGet Dependencies
- `Newtonsoft.Json` `13.0.4`
- `winfsp.net` `2.1.25156`
  - 安装的`WinFsp`也应是2.1版本。否则dll版本不匹配
- `NaturalSort.Extension` `4.4.1`
