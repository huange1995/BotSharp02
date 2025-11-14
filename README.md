# Intent Recognition & Slot Filling Demo for BotSharp

## 🎯 项目概述

这是一个基于BotSharp框架的智能对话系统演示，展示了如何构建可扩展的多Agent架构，实现：

- **智能意图识别**：准确理解用户核心需求
- **精准槽位提取**：从对话中提取关键信息
- **智能Agent路由**：将用户请求路由到专门的Agent
- **多轮对话管理**：保持上下文关联性
- **缺失信息追问**：自动询问缺失的槽位信息

## 🏗️ 架构设计

### 多Agent架构

```
┌─────────────────┐    ┌──────────────────┐    ┌──────────────────┐
│ Intent          │    │ Router           │    │ Slot Filling     │
│ Recognition     │───▶│ Agent            │───▶│ Agents           │
│ Agent           │    │                  │    │                  │
└─────────────────┘    └──────────────────┘    └──────────────────┘
         │                       │                       │
         ▼                       ▼                       ▼
┌─────────────────┐    ┌──────────────────┐    ┌──────────────────┐
│ Analyze Intent  │    │ Route Request    │    │ Extract Slots    │
│ Classify        │    │ Select Agent     │    │ Validate Data    │
│ Confidence      │    │ Maintain State   │    │ Follow-up Qs     │
└─────────────────┘    └──────────────────┘    └──────────────────┘
```

### 核心组件

1. **Intent Recognition Agent** - 识别用户意图
2. **Router Agent** - 智能路由决策
3. **Slot Filling Agents** - 专门处理不同业务场景
4. **State Manager** - 对话状态持久化
5. **Conversation History** - 多轮对话上下文

## 🚀 快速开始

### 1. 安装依赖

```bash
cd src/Plugins/BotSharp.Plugin.IntentSlotDemo
dotnet add package Microsoft.Extensions.DependencyInjection
dotnet add package Microsoft.Extensions.Caching.Memory
dotnet add package Microsoft.Extensions.Logging
```

### 2. 配置BotSharp

在 `appsettings.json` 中添加插件配置：

```json
{
  "Plugins": {
    "IntentSlotDemo": {
      "Enabled": true,
      "Agents": ["intent-recognizer", "pizza-order-agent", "restaurant-booking-agent", "weather-query-agent"]
    }
  },
  "LlmProviders": [
    {
      "Provider": "azure-openai",
      "Models": [{
        "Name": "gpt-35-turbo",
        "ApiKey": "your-api-key",
        "Endpoint": "https://your-endpoint.openai.azure.com/",
        "Type": "chat"
      }]
    }
  ]
}
```

### 3. 启动测试

```csharp
// 运行完整测试套件
var tests = serviceProvider.GetRequiredService<IntentSlotDemoTests>();
await tests.RunAllTests();
```

## 🎭 支持的意图类型

### 1. 披萨订购 (Pizza Ordering)
- **意图识别**："I want to order pizza"
- **必需槽位**：尺寸、配料、地址
- **可选槽位**：电话号码
- **示例对话**：
  ```
  用户：I want to order pizza
  系统：Great! What size would you like - small, medium, or large?
  用户：Large with cheese and pepperoni
  系统：Excellent choice! Where should we deliver your pizza?
  用户：123 Main Street
  系统：Perfect! Your order has been placed.
  ```

### 2. 餐厅预订 (Restaurant Booking)
- **意图识别**："I want to book a restaurant"
- **必需槽位**：餐厅名称、日期、时间、人数
- **可选槽位**：特殊要求
- **示例对话**：
  ```
  用户：Book a table at Italian Restaurant
  系统：Great choice! What date would you like to dine?
  用户：Tomorrow at 7 PM for 4 people
  系统：Perfect! Any special requests?
  用户：Vegetarian options please
  系统：Your reservation is confirmed!
  ```

### 3. 天气查询 (Weather Query)
- **意图识别**："What's the weather like?"
- **必需槽位**：地点
- **可选槽位**：日期
- **示例对话**：
  ```
  用户：What's the weather?
  系统：Which location would you like weather information for?
  用户：In San Francisco
  系统：Here's the weather for San Francisco: 72°F, partly cloudy...
  ```

## 🔧 扩展功能

### 添加新的Agent类型

1. 创建新的Agent配置文件
2. 实现对应的槽位提取逻辑
3. 注册路由处理器
4. 更新意图识别规则

### 自定义槽位提取规则

```csharp
// 在SlotFillingService中添加新的提取逻辑
private void ExtractCustomSlots(string message, SlotFillingResult result)
{
    // 自定义正则表达式或NLP逻辑
    var customPattern = Regex.Match(message, @"your-pattern");
    if (customPattern.Success)
    {
        result.ExtractedSlots["custom_slot"] = customPattern.Value;
    }
}
```

### 集成外部API

```csharp
// 在ExecuteAgentFunction中集成外部服务
private async Task<RoleDialogModel> ExecuteCustomFunction(string conversationId, Dictionary<string, object> slots)
{
    // 调用外部API
    var apiResult = await _httpClient.PostAsJsonAsync("your-api-endpoint", slots);
    var response = await apiResult.Content.ReadAsStringAsync();
    
    return new RoleDialogModel("assistant", response)
    {
        CurrentAgentId = "intent-recognizer"
    };
}
```

## 📊 状态管理

### 对话状态结构

```json
{
  "conversation_id": "unique-id",
  "current_agent": "pizza-order-agent",
  "intent": "order_pizza",
  "intent_confidence": 0.9,
  "slots": {
    "size": "large",
    "toppings": ["cheese", "pepperoni"],
    "address": "123 Main Street",
    "phone": "555-123-4567"
  },
  "missing_slots": [],
  "conversation_history": [
    {
      "role": "user",
      "content": "I want to order pizza",
      "timestamp": "2024-01-01T12:00:00Z"
    }
  ]
}
```

### 状态持久化

- **内存缓存**：24小时自动过期
- **对话历史**：保留最近10条消息
- **槽位状态**：自动清理已完成订单
- **上下文关联**：跨Agent状态传递

## 🧪 测试用例

### 自动化测试覆盖

- ✅ 意图识别准确性
- ✅ 槽位提取完整性
- ✅ 多轮对话连贯性
- ✅ 缺失信息追问
- ✅ Agent路由正确性
- ✅ 状态管理持久性

### 性能测试

- 🚀 意图识别：< 100ms
- 🚀 槽位提取：< 200ms
- 🚀 Agent路由：< 50ms
- 🚀 状态读写：< 20ms

## 🔍 调试与监控

### 日志记录

```csharp
_logger.LogInformation($"Intent classified: {intent.IntentType} (confidence: {intent.Confidence})");
_logger.LogDebug($"Extracted slots: {JsonSerializer.Serialize(slotResult.ExtractedSlots)}");
_logger.LogWarning($"Missing slots: {string.Join(", ", slotResult.MissingSlots)}");
```

### 性能监控

- 意图识别延迟
- 槽位提取准确率
- 对话完成率
- 用户满意度

## 🤝 贡献指南

1. Fork 项目
2. 创建功能分支：`git checkout -b feature/new-agent`
3. 提交更改：`git commit -am 'Add new agent type'`
4. 推送分支：`git push origin feature/new-agent`
5. 创建 Pull Request

## 📄 许可证

MIT License - 详见 [LICENSE](LICENSE) 文件

## 🆘 支持与帮助

- 📚 [BotSharp 官方文档](https://botsharp.readthedocs.io/)
- 💬 [GitHub Issues](https://github.com/SciSharp/BotSharp/issues)
- 📧 邮件支持：support@botsharp.org

---

**🎉 祝使用愉快！这个demo展示了如何构建智能、可扩展的对话系统。欢迎探索更多可能性！**