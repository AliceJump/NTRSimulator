# NTRSimulator 项目使用说明

## 项目概述

NTRSimulator 是一个基于 .NET 8 的游戏服务模拟器，适配的游戏是**《少女前线2：追放》（Girls' Frontline 2: Exilium，代码内代号 GF2）的国服客户端**。它本地模拟客户端登录、SDK 接口、游戏 TCP 服务和资源数据。

解决方案里包含这些核心模块：

- `NTRSimulator`：主宿主程序，统一启动 HTTP 服务、游戏服务、数据库和命令系统
- `NTRSimulator.SDKServer`：HTTP 接口层，负责拦截和返回 SDK 相关请求
- `NTRSimulator.GameServer`：游戏 TCP 服务，处理客户端协议包
- `NTRSimulator.Database`：PostgreSQL 数据层，自动建库并执行迁移
- `NTRSimulator.Command`：控制台和游戏内命令系统
- `NTRSimulator.Common.Table`：客户端表数据加载与缓存（现在支持自动下载）
- `NTRSimulator.PcapParser`：pcap 抓包解析工具

## 适配的客户端

README 只写了"CN Game Client is REQUIRED"，**没有明说具体版本号**，但版本固定在代码里：

- `NTRSimulator.Common/Utils/StaticConfig.cs`：
  - `GameClientVersion = 4.0.5136`
  - `ClientVersion = 4.0.5136.0.0`
  - `AbResourceVersion = 4.0.5136.13967.27078`（资源/AB 版本，与上游 "proto v0.1.8" 提交一致）
  - `BinaryVersion = 4.0.5136.2988`
  - `StcVersion = 1152911`（表数据版本，服务端自动从国服 CDN 下载）
- 资源域名 `gf2-cn.cdn.sunborngame.com` / `gf2-sdk.sunborngame.com` 为国服专服域名
- 客户端目录固定为 `GF2Exilium\GF2 Game\`

结论：**需要安装国服 4.0.5136 版本的客户端**。客户端版本更新后，需要等上游更新协议（proto）才能继续使用。

## 运行依赖

- `.NET 8 SDK`
- `PostgreSQL`
- [daiyan-patcher](https://github.com/raphaeIl/daiyan-patcher/releases)（上游已用它替代 mitmproxy，用于把 SDK 流量重定向到本机 443）
- 国服 4.0.5136 客户端（README 中明确要求）

## 配置说明

主要配置文件是：

- `NTRSimulator/appsettings.json`
- `NTRSimulator.SDKServer/appsettings.json`

关键配置项：

- `ConnectionStrings:Postgres`：PostgreSQL 连接串，默认是 `Host=localhost;Port=5432;Database=ntrsimulator;Username=postgres;Password=password`
- `GameServer:Port`：游戏 TCP 端口，默认 `7001`
- `Kestrel`：HTTP 服务监听地址，默认监听 `443` 和 `80`

如果你的 PostgreSQL 密码不是 `password`，需要先改连接串。

## 启动前准备

1. 克隆仓库
2. 配好 PostgreSQL
3. 生成项目（`dotnet build NTRSimulator.sln`）

> 表数据不再需要手动复制。上游新增了自动表下载器，服务端启动时会从国服 CDN
> （`bk_stc_pb.zip`）下载表文件到 `Resources/Tables/`。若编译后报表缺失，重启一次服务端即可触发下载。

## 启动步骤（上游推荐：patcher 方案）

1. 启动主服务程序 `NTRSimulator`（等表数据下载完成）
2. 下载最新 [daiyan-patcher](https://github.com/raphaeIl/daiyan-patcher/releases)（`daiyan.dll` + `launcher.exe`），放进游戏目录 `GF2Exilium\GF2 Game\`
3. 以**管理员身份**运行 `launcher.exe`（它会 patch 客户端，把 `sunborngame.com` 的 SDK 流量重定向到 `127.0.0.1:443`）

## 启动步骤（本地保留的替代方案：mitmproxy）

仓库里仍保留了 `proxy.bat` / `proxy.py`（本仓库有本地增强版），不想用 patcher 时可以走流量转发：

1. 启动主服务程序 `NTRSimulator`
2. 运行 `proxy.bat`（启动 mitmproxy，监听 10808，按 `local:GF2_Exilium.exe` 模式劫持客户端）
3. 启动游戏客户端

`proxy.py` 的重定向规则（本地增强版）：

- SDK HTTP：`117.135.214.239:443` 及所有 `*.sunborngame.com` HTTP 请求 → `127.0.0.1:443`
- 游戏 TCP：官方 7001/7027 端口的连接 → `127.0.0.1:7001`
- 跳过 `sentry-cn.sunborngame.com`、`101.200.221.195` 等无需劫持的 TLS 连接

> 使用 mitm 方案需要先安装 mitmproxy 的系统证书，否则客户端握手会失败。

## 登录与账号行为

- 正常流程：客户端经 SDK 登录拿到 token，GameServer 用 token 换取会话。
- 本仓库本地改动：**token 无效/过期时不再拒绝登录**，而是按客户端上报的 OpenId 创建或复用一个
  `local:<OpenId>` 本地账号（60 级），方便单机直接进游戏。

## 常用命令

命令系统支持控制台和游戏内聊天命令：

- `/help [command]`：列出命令或查看某个命令的帮助
- `/inventory addall [type]`：把全部道具/角色/武器等加入背包（可按类型过滤）
- `/timewarp <serverTime> [uid]`：把游戏内时钟设到指定服务器时间（用于切换卡池/活动展示，支持 `timewarp serverTime=<值> uid=<值>` 写法）

## 常见问题

- 如果编译时报很多 proto 相关错误，先清理解决方案再重新编译（构建时会用 `GoogIe.Protobuf` 自定义包重新生成协议代码）
- 如果提示 NuGet 包不存在，README 建议使用可访问外网的网络环境，因为项目使用了自定义 NuGet 源
- mitm 控制台没有任何流量，通常是证书没有正确安装

## 功能完成度

上游 README 标记已实现的功能包括：

- 抽卡（含皮肤抽卡）
- 角色、武器、武器模组、道具
- 角色皮肤、武器皮肤、武器模组皮肤
- 武器装备与切换、角色默认 SSR 武器发放
- 命令系统
- 普通宿舍
- 大厅背景切换、Skin Component（时装部件）
- 部分 3D 宿舍支持（修复 3D 宿舍/婚礼过场动画）

未完成项包括：

- 完整 3D 宿舍
- 宿舍好感系统
- 剧情
- 内置 GM

## 一句话总结

这个项目本质上是一个面向国服 4.0.5136 客户端的本地游戏后端模拟器：先启动 .NET 服务（表数据会自动下载），再用 daiyan-patcher（或 mitmproxy 方案）把客户端流量导到本机，数据库准备好后，客户端就会访问本地模拟的登录、SDK 和游戏服务。
