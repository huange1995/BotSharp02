# 🎭 BotSharp 意图识别与槽位提取演示对话

## 场景1：披萨订购完整流程

```
👤 用户: 你好，我想订个披萨
🤖 意图识别Agent: Hello! I'm here to help you with pizza orders, restaurant bookings, or weather queries. What can I do for you today?
🤖 Router: I'll help you order_pizza. Let me connect you to the right assistant.
🤖 披萨Agent: Great! I'd be happy to help you order a pizza. What size would you like - small, medium, or large?

👤 用户: 我要一个大号的，加芝士和意大利辣肠
🤖 披萨Agent: Perfect! A large pizza. What toppings would you like?
📊 状态更新: size=large, toppings=[cheese, pepperoni]

👤 用户: 送到123主街
🤖 披萨Agent: Excellent choice! Where should we deliver your pizza?
📊 状态更新: address=123 Main Street

👤 用户: 我的电话是555-123-4567
🤖 披萨Agent: Got it! Your pizza will be delivered to 123 Main Street. What's your phone number for delivery contact?
📊 状态更新: phone=555-123-4567
🤖 披萨Agent: Perfect! Your pizza order has been placed and will be delivered to 123 Main Street within 30-45 minutes. Enjoy your meal! 🍕

✅ 订单完成 - 自动清空状态，返回意图识别Agent
```

## 场景2：餐厅预订多轮对话

```
👤 用户: 我想预订餐厅
🤖 意图识别Agent: I'd be happy to help you with that. What would you like to do?
🤖 Router: I'll help you book_restaurant. Let me connect you to the restaurant booking assistant.
🤖 餐厅Agent: I'd be happy to help you make a restaurant reservation. Which restaurant would you like to book?

👤 用户: 意大利餐厅，明天晚上7点，4个人
🤖 餐厅Agent: Great! Italian Restaurant is an excellent choice. What date would you like to dine?
📊 状态更新: restaurant_name=Italian Restaurant, date=tomorrow, time=7:00 PM, number_of_people=4

👤 用户: 我们需要素食选项
🤖 餐厅Agent: Noted! Let me confirm your reservation details:
           - Restaurant: Italian Restaurant
           - Date: tomorrow
           - Time: 7:00 PM
           - Party size: 4 people
           - Special requests: vegetarian options

           Would you like me to proceed with this reservation?
📊 状态更新: special_requests=vegetarian options
🤖 餐厅Agent: Perfect! Your reservation at Italian Restaurant has been confirmed for tomorrow at 7:00 PM for 4 people. We look forward to seeing you! 🍽️

✅ 预订完成 - 自动清空状态，返回意图识别Agent
```

## 场景3：天气查询快速响应

```
👤 用户: 天气怎么样？
🤖 意图识别Agent: I can help you check the weather. What location are you interested in?
🤖 Router: I'll help you query_weather. Let me connect you to the weather assistant.
🤖 天气Agent: I can help you check the weather. Which location are you interested in?

👤 用户: 旧金山
🤖 天气Agent: Checking weather for San Francisco...
📊 状态更新: location=San Francisco
🤖 天气Agent: Here's the weather information for San Francisco:
           🌡️ Temperature: 72°F (feels like 75°F)
           ☁️ Conditions: Partly cloudy
           💨 Wind: 8 mph from Southwest
           💧 Humidity: 65%
           🌡️ High/Low: 78°F / 65°F

           Great weather for outdoor activities! 🌤️

✅ 查询完成 - 自动清空状态，返回意图识别Agent
```

## 场景4：缺失信息智能追问

```
👤 用户: 我要订披萨
🤖 意图识别Agent: I'd be happy to help you order pizza!
🤖 Router: Route to pizza-order-agent
🤖 披萨Agent: Great! What size would you like - small, medium, or large?

👤 用户: 大号的
🤖 披萨Agent: Perfect! A large pizza. What toppings would you like?
📊 状态更新: size=large

👤 用户: 只要芝士
🤖 披萨Agent: Excellent choice! Where should we deliver your pizza?
📊 状态更新: toppings=[cheese]

👤 用户: 送到哪里？
🤖 披萨Agent: I need your delivery address to complete the order. Could you please provide your delivery address?
📊 状态检查: missing_slots=[address]

👤 用户: 456 Oak Avenue, Boston
🤖 披萨Agent: Got it! Your pizza will be delivered to 456 Oak Avenue, Boston. What's your phone number for delivery contact?
📊 状态更新: address=456 Oak Avenue, Boston

👤 用户: 跳过电话，直接下单
🤖 披萨Agent: Perfect! Your pizza order has been placed and will be delivered to 456 Oak Avenue, Boston within 30-45 minutes. Enjoy your meal! 🍕

✅ 订单完成 - 处理可选槽位的灵活性
```

## 场景5：多意图连续对话

```
👤 用户: 订个大号披萨，芝士加辣肠
🤖 系统: [完成披萨订购流程]

👤 用户: 现在看看波士顿的天气怎么样？
🤖 意图识别Agent: [检测到新的意图]
🤖 Router: 切换到 weather-query-agent
🤖 天气Agent: Here's the weather information for Boston:
           🌡️ Temperature: 68°F
           ☁️ Conditions: Clear sky
           💨 Wind: 5 mph
           💧 Humidity: 55%

👤 用户: 顺便帮我预订明天晚上8点的意大利餐厅，2个人
🤖 意图识别Agent: [检测到餐厅预订意图]
🤖 Router: 切换到 restaurant-booking-agent
🤖 餐厅Agent: I'd be happy to help you make a restaurant reservation. Which restaurant would you like to book?

👤 用户: 就刚才那个意大利餐厅吧
🤖 餐厅Agent: Great! For tomorrow at 8:00 PM for 2 people. Any special requests?
📊 状态更新: restaurant_name=Italian Restaurant, date=tomorrow, time=8:00 PM, number_of_people=2
🤖 餐厅Agent: Perfect! Your reservation is confirmed!

✅ 展示系统在多轮对话中的意图切换能力
```

## 场景6：错误处理与重试

```
👤 用户: 我要订披萨
🤖 系统: Great! What size would you like?

👤 用户: 超大号的！
🤖 披萨Agent: I understand you want a large pizza. We have small, medium, or large sizes. Which would you prefer?
📊 输入验证: "超大号" → 无法识别 → 重新询问

👤 用户: 那就大号的吧
🤖 披萨Agent: Perfect! A large pizza. What toppings would you like?
📊 状态更新: size=large

👤 用户: 送到123主街，电话ABC-DEF-GHIJ
🤖 披萨Agent: I have your address as 123 Main Street. For the phone number, could you please provide it in numbers (like 555-123-4567)?
📊 电话格式验证失败 → 重新询问

👤 用户: 555-123-4567
🤖 披萨Agent: Perfect! Your order is confirmed!

✅ 展示输入验证和错误恢复机制
```

## 🎯 核心特性展示

### 1. 智能意图识别
- 准确理解用户核心需求
- 支持模糊匹配和置信度评估
- 处理多语言和口语化表达

### 2. 精准槽位提取
- 正则表达式和NLP结合
- 支持列表、日期、数字等多种数据类型
- 上下文关联提取

### 3. 智能Agent路由
- 基于意图的动态路由
- Agent间无缝切换
- 状态信息传递

### 4. 多轮对话管理
- 24小时状态持久化
- 对话历史记录
- 上下文保持和恢复

### 5. 缺失信息追问
- 自动识别缺失槽位
- 智能追问策略
- 可选槽位灵活处理

### 6. 错误处理机制
- 输入验证和格式化
- 错误恢复和重试
- 用户友好的错误提示

## 🔧 技术亮点

1. **模块化架构**：易于扩展新的Agent类型
2. **插件化设计**：无缝集成BotSharp框架
3. **状态管理**：内存缓存 + 持久化存储
4. **性能优化**：快速响应，低延迟
5. **测试覆盖**：全面的自动化测试

这个演示展示了如何构建一个智能、可扩展的对话系统，能够处理复杂的业务逻辑和多轮对话场景！🚀