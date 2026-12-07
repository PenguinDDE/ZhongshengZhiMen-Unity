# 《众生之门》 (ZhongshengZhiMen-Unity)

基于 **Unity 6 (`6000.0.85f2`) + URP** 构建的 3D 开放世界动作 RPG，致敬《罗小黑战记 / 众生之门》世界观与《塞尔达传说：旷野之息》化学引擎玩法。

## 核心特性
- **262.44 km² 无缝大世界**：16,200m × 16,200m 连续大陆，覆盖白石镇、岚溪湖、北境镜海、苍穹雪峰、黑曜火山口、樱花高地、冰渊与外域神祠等 17 个生态境域。
- **原著灵质体系**：保留六大灵质系别、双系空间领域、剑技连招、弓箭瞄准与 38°–105° 全向斜坡/直墙攀爬系统。
- **旷野之息式化学引擎**：水/冰/火/风元素反应（如水/冰箭击中熔岩生成蒸汽上升气流与冷却玄武岩踏脚石）、可燃草丛与炸药桶连锁反应、箭术机关与玄冰宝箱。
- **跨平台自适应 UI**：PC 键鼠与移动端触控自动识别切换，支持全分辨率自适应与自定义 RenderScale（最高 150% 超采样）。

## 克隆后运行指南（必读）

为符合 GitHub 单文件 100 MB 限制，体积约 `531.8 MB` 的烘焙场景 `Assets/Scenes/ZhongshengOpenWorld.unity` 与 `Assets/Generated/` 已在 `.gitignore` 中排除，克隆后只需 **1 步** 即可在本地完整重建：

1. 使用 **Unity `6000.0.85f2`** 打开本工程目录。
2. 在顶部菜单栏执行 **`众生之门 (Zhongsheng) -> BuildFullOpenWorld`**（或通过命令行调用 `ZhongshengZhiMen.EditorTools.ZhongshengWorldBuilder.BuildFullOpenWorld`），等待自动生成地形、水体、植被、营地与场景。
3. 打开生成的 `Assets/Scenes/ZhongshengOpenWorld.unity`，点击 **Play** 即可游玩。
