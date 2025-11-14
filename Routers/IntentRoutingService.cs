using BotSharp.Abstraction.Routing;
using BotSharp.Plugin.IntentSlotDemo.Services;
using BotSharp.Plugin.IntentSlotDemo.Providers;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using BotSharp.Plugin.IntentSlotDemo;

namespace BotSharp.Plugin.IntentSlotDemo.Routers;

public class IntentRoutingService : IIntentRoutingService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly Services.IExtendedConversationStateManager _stateManager;
    private readonly Dictionary<string, IRoutingHandler> _handlers;

    public IntentRoutingService(IServiceProvider serviceProvider, Services.IExtendedConversationStateManager stateManager)
    {
        _serviceProvider = serviceProvider;
        _stateManager = stateManager;
        _handlers = new Dictionary<string, IRoutingHandler>();
        
        // 注册路由处理器
        var handlers = serviceProvider.GetServices<IRoutingHandler>();
        foreach (var handler in handlers)
        {
            _handlers[handler.Name] = handler;
        }
    }

    public async Task<RoleDialogModel> RouteToAgent(string conversationId, string userMessage, string currentAgentId)
    {
        // 获取当前对话状态
        var states = await _stateManager.GetConversationStates(conversationId);
        
        // 如果是意图识别Agent，分析用户意图
        if (currentAgentId == "intent-recognizer")
        {
            return await AnalyzeIntentAndRoute(conversationId, userMessage, states);
        }
        
        // 如果是槽位提取Agent，处理槽位填充
        return await HandleSlotFilling(conversationId, userMessage, currentAgentId, states);
    }

    public async Task<IntentClassification> AnalyzeIntent(string userMessage)
    {
        return await ClassifyIntent(userMessage);
    }

    public async Task<RoleDialogModel> HandleSlotFilling(string conversationId, string userMessage, string agentId)
    {
        var states = await _stateManager.GetConversationStates(conversationId);
        return await HandleSlotFilling(conversationId, userMessage, agentId, states);
    }

    private async Task<RoleDialogModel> AnalyzeIntentAndRoute(string conversationId, string userMessage, Dictionary<string, object> states)
    {
        // 意图分类逻辑
        var intent = await ClassifyIntent(userMessage);
        
        // 根据意图路由到相应的Agent
        switch (intent.IntentType)
        {
            case "order_pizza":
                await _stateManager.SetConversationState(conversationId, "intent", "order_pizza");
                await _stateManager.SetConversationState(conversationId, "intent_confidence", intent.Confidence);
                
                if (_handlers.ContainsKey("order_pizza"))
                {
                    var functionCall = new FunctionCallFromLlm
                    {
                        Function = "order_pizza",
                        Arguments = new Dictionary<string, object> { { "confidence", intent.Confidence } }
                    };
                    
                    return await _handlers["order_pizza"].Handle(null, functionCall);
                }
                break;
                
            case "book_restaurant":
                await _stateManager.SetConversationState(conversationId, "intent", "book_restaurant");
                await _stateManager.SetConversationState(conversationId, "intent_confidence", intent.Confidence);
                
                if (_handlers.ContainsKey("book_restaurant"))
                {
                    var functionCall = new FunctionCallFromLlm
                    {
                        Function = "book_restaurant",
                        Arguments = new Dictionary<string, object> { { "confidence", intent.Confidence } }
                    };
                    
                    return await _handlers["book_restaurant"].Handle(null, functionCall);
                }
                break;
                
            case "query_weather":
                await _stateManager.SetConversationState(conversationId, "intent", "query_weather");
                await _stateManager.SetConversationState(conversationId, "intent_confidence", intent.Confidence);
                
                if (_handlers.ContainsKey("query_weather"))
                {
                    var functionCall = new FunctionCallFromLlm
                    {
                        Function = "query_weather",
                        Arguments = new Dictionary<string, object> { { "confidence", intent.Confidence } }
                    };
                    
                    return await _handlers["query_weather"].Handle(null, functionCall);
                }
                break;
                
            case "greeting":
                return new RoleDialogModel("assistant", "Hello! I'm here to help you with pizza orders, restaurant bookings, or weather queries. What can I do for you today?")
                {
                    CurrentAgentId = "intent-recognizer"
                };
                
            case "help":
                return new RoleDialogModel("assistant", "I can help you with:\n- Ordering pizza\n- Booking restaurant tables\n- Checking weather information\n\nJust tell me what you'd like to do!")
                {
                    CurrentAgentId = "intent-recognizer"
                };
        }
        
        // 如果意图不明确，要求澄清
        return new RoleDialogModel("assistant", "I'm not sure what you'd like to do. Could you please clarify? You can order pizza, book a restaurant, or check the weather.")
        {
            CurrentAgentId = "intent-recognizer"
        };
    }

    private async Task<RoleDialogModel> HandleSlotFilling(string conversationId, string userMessage, string currentAgentId, Dictionary<string, object> states)
    {
        var slotFillingService = _serviceProvider.GetRequiredService<ISlotFillingService>();
        
        // 提取槽位
        var slotResult = await slotFillingService.ExtractSlots(currentAgentId, userMessage, states);
        
        // 更新对话状态
        foreach (var slot in slotResult.ExtractedSlots)
        {
            await _stateManager.SetConversationState(conversationId, slot.Key, slot.Value);
        }
        
        // 检查槽位是否完整
        if (slotResult.IsComplete)
        {
            // 槽位完整，执行最终操作
            return await ExecuteAgentFunction(conversationId, currentAgentId, slotResult.ExtractedSlots);
        }
        else
        {
            // 槽位不完整，生成追问
            return new RoleDialogModel("assistant", slotResult.FollowUpQuestion)
            {
                CurrentAgentId = currentAgentId
            };
        }
    }

    private async Task<RoleDialogModel> ExecuteAgentFunction(string conversationId, string agentId, Dictionary<string, object> slots)
    {
        // 根据Agent类型执行相应的功能
        switch (agentId)
        {
            case "pizza-order-agent":
                return await ExecutePizzaOrder(conversationId, slots);
            case "restaurant-booking-agent":
                return await ExecuteRestaurantBooking(conversationId, slots);
            case "weather-query-agent":
                return await ExecuteWeatherQuery(conversationId, slots);
            default:
                return new RoleDialogModel("assistant", "I'm sorry, I couldn't process your request.")
                {
                    CurrentAgentId = agentId
                };
        }
    }

    private async Task<RoleDialogModel> ExecutePizzaOrder(string conversationId, Dictionary<string, object> slots)
    {
        var size = slots["size"]?.ToString();
        var toppings = slots["toppings"] as List<string> ?? new List<string>();
        var address = slots["address"]?.ToString();
        var phone = slots.ContainsKey("phone") ? slots["phone"]?.ToString() : "Not provided";
        
        // 这里可以集成实际的披萨订购API
        var orderSummary = $"Perfect! Your pizza order has been placed:\n" +
                          $"🍕 Size: {size}\n" +
                          $"🧀 Toppings: {string.Join(", ", toppings)}\n" +
                          $"📍 Delivery Address: {address}\n" +
                          $"📞 Phone: {phone}\n\n" +
                          $"Your pizza will be delivered within 30-45 minutes. Enjoy your meal!";
        
        // 清空相关状态
        await _stateManager.ClearConversationState(conversationId, "size");
        await _stateManager.ClearConversationState(conversationId, "toppings");
        await _stateManager.ClearConversationState(conversationId, "address");
        await _stateManager.ClearConversationState(conversationId, "phone");
        
        return new RoleDialogModel("assistant", orderSummary)
        {
            CurrentAgentId = "intent-recognizer" // 返回意图识别Agent
        };
    }

    private async Task<RoleDialogModel> ExecuteRestaurantBooking(string conversationId, Dictionary<string, object> slots)
    {
        var restaurantName = slots["restaurant_name"]?.ToString();
        var date = slots["date"]?.ToString();
        var time = slots["time"]?.ToString();
        var numberOfPeople = slots["number_of_people"]?.ToString();
        var specialRequests = slots.ContainsKey("special_requests") ? slots["special_requests"]?.ToString() : "None";
        
        // 这里可以集成实际的餐厅预订API
        var bookingSummary = $"Excellent! Your reservation has been confirmed:\n" +
                             $"🍽️ Restaurant: {restaurantName}\n" +
                             $"📅 Date: {date}\n" +
                             $"🕐 Time: {time}\n" +
                             $"👥 Party Size: {numberOfPeople} people\n" +
                             $"📝 Special Requests: {specialRequests}\n\n" +
                             $"We look forward to seeing you!";
        
        // 清空相关状态
        await _stateManager.ClearConversationState(conversationId, "restaurant_name");
        await _stateManager.ClearConversationState(conversationId, "date");
        await _stateManager.ClearConversationState(conversationId, "time");
        await _stateManager.ClearConversationState(conversationId, "number_of_people");
        await _stateManager.ClearConversationState(conversationId, "special_requests");
        
        return new RoleDialogModel("assistant", bookingSummary)
        {
            CurrentAgentId = "intent-recognizer" // 返回意图识别Agent
        };
    }

    private async Task<RoleDialogModel> ExecuteWeatherQuery(string conversationId, Dictionary<string, object> slots)
    {
        var location = slots["location"]?.ToString();
        var date = slots.ContainsKey("date") ? slots["date"]?.ToString() : "today";
        
        // 这里可以集成实际的天气API
        var weatherInfo = $"Here's the weather information for {location}:\n" +
                         $"🌡️ Temperature: 72°F (feels like 75°F)\n" +
                         $"☁️ Conditions: Partly cloudy\n" +
                         $"💨 Wind: 8 mph from Southwest\n" +
                         $"💧 Humidity: 65%\n" +
                         $"🌡️ High/Low: 78°F / 65°F\n\n" +
                         $"Great weather for outdoor activities! 🌤️";
        
        // 清空相关状态
        await _stateManager.ClearConversationState(conversationId, "location");
        await _stateManager.ClearConversationState(conversationId, "date");
        
        return new RoleDialogModel("assistant", weatherInfo)
        {
            CurrentAgentId = "intent-recognizer" // 返回意图识别Agent
        };
    }

    private async Task<IntentClassification> ClassifyIntent(string message)
    {
        try
        {
            var doubaoProvider = _serviceProvider.GetRequiredService<DoubaoProvider>();
            var intent = await doubaoProvider.ClassifyIntentAsync(message);
            
            // 解析豆包返回的意图
            intent = intent.ToLower().Trim();
            
            switch (intent)
            {
                case "order_pizza":
                    return new IntentClassification("order_pizza", 0.9);
                case "book_restaurant":
                    return new IntentClassification("book_restaurant", 0.9);
                case "query_weather":
                    return new IntentClassification("query_weather", 0.9);
                case "greeting":
                    return new IntentClassification("greeting", 0.8);
                case "help":
                    return new IntentClassification("help", 0.8);
                default:
                    // 如果豆包无法识别，使用备用规则
                    return FallbackClassifyIntent(message);
            }
        }
        catch (Exception ex)
        {
            // 如果豆包API调用失败，使用备用规则
            return FallbackClassifyIntent(message);
        }
    }

    private IntentClassification FallbackClassifyIntent(string message)
    {
        var lowerMessage = message.ToLower();
        
        // 披萨订购意图
        if (lowerMessage.Contains("pizza") || lowerMessage.Contains("order") && (lowerMessage.Contains("food") || lowerMessage.Contains("delivery")))
        {
            return new IntentClassification("order_pizza", 0.9);
        }
        
        // 餐厅预订意图
        if (lowerMessage.Contains("restaurant") || lowerMessage.Contains("book") || lowerMessage.Contains("reservation") || lowerMessage.Contains("table"))
        {
            return new IntentClassification("book_restaurant", 0.9);
        }
        
        // 天气查询意图
        if (lowerMessage.Contains("weather") || lowerMessage.Contains("forecast") || lowerMessage.Contains("temperature"))
        {
            return new IntentClassification("query_weather", 0.9);
        }
        
        // 问候意图
        if (lowerMessage.Contains("hello") || lowerMessage.Contains("hi") || lowerMessage.Contains("hey") || lowerMessage.Contains("good morning") || lowerMessage.Contains("good afternoon"))
        {
            return new IntentClassification("greeting", 0.8);
        }
        
        // 帮助意图
        if (lowerMessage.Contains("help") || lowerMessage.Contains("assist") || lowerMessage.Contains("what can you do"))
        {
            return new IntentClassification("help", 0.8);
        }
        
        // 模糊匹配
        if (lowerMessage.Contains("food") || lowerMessage.Contains("eat") || lowerMessage.Contains("dinner") || lowerMessage.Contains("lunch"))
        {
            return new IntentClassification("order_pizza", 0.6); // 默认食物相关到披萨
        }
        
        return new IntentClassification("unknown", 0.0);
    }


}
