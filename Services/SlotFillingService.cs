using System.Text.Json;
using BotSharp.Plugin.IntentSlotDemo;
using BotSharp.Plugin.IntentSlotDemo.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace BotSharp.Plugin.IntentSlotDemo.Services;

public class ConversationStateManager : IConversationStateManager
{
    private readonly Dictionary<string, Dictionary<string, object>> _conversationStates = new();

    public Task<Dictionary<string, object>> GetConversationStates(string conversationId)
    {
        if (!_conversationStates.ContainsKey(conversationId))
        {
            _conversationStates[conversationId] = new Dictionary<string, object>();
        }
        
        return Task.FromResult(_conversationStates[conversationId]);
    }

    public Task SetConversationState(string conversationId, string key, object value)
    {
        if (!_conversationStates.ContainsKey(conversationId))
        {
            _conversationStates[conversationId] = new Dictionary<string, object>();
        }
        
        _conversationStates[conversationId][key] = value;
        return Task.CompletedTask;
    }

    public Task ClearConversationState(string conversationId, string key)
    {
        if (_conversationStates.ContainsKey(conversationId))
        {
            _conversationStates[conversationId].Remove(key);
        }
        
        return Task.CompletedTask;
    }
}

public class SlotFillingService : ISlotFillingService
{
    private readonly IConversationStateManager _stateManager;
    private readonly IServiceProvider _serviceProvider;
    
    public SlotFillingService(IConversationStateManager stateManager, IServiceProvider serviceProvider)
    {
        _stateManager = stateManager;
        _serviceProvider = serviceProvider;
    }

    public async Task<SlotFillingResult> ExtractSlots(string agentId, string userMessage, Dictionary<string, object> currentStates)
    {
        var result = new SlotFillingResult
        {
            ExtractedSlots = new Dictionary<string, object>(currentStates),
            MissingSlots = new List<string>()
        };

        try
        {
            // 使用豆包Provider进行智能槽位提取
            var doubaoProvider = _serviceProvider.GetRequiredService<DoubaoProvider>();
            var extractedSlots = await doubaoProvider.ExtractSlotsAsync(userMessage, agentId, currentStates);

            if (extractedSlots != null && extractedSlots.Count > 0)
            {
                foreach (var kv in extractedSlots)
                {
                    if (kv.Value != null && kv.Value.ToString() != string.Empty)
                    {
                        result.ExtractedSlots[kv.Key] = kv.Value;
                    }
                }
            }
            else
            {
                // 如果豆包没有返回数据，使用备用规则
                await FallbackExtractSlots(agentId, userMessage, result);
            }
        }
        catch (Exception ex)
        {
            // 如果豆包API调用失败，使用备用规则
            await FallbackExtractSlots(agentId, userMessage, result);
        }

        // 检查是否所有必需槽位都已填充
        result.IsComplete = result.MissingSlots.Count == 0;
        
        if (!result.IsComplete)
        {
            result.FollowUpQuestion = await GenerateFollowUpQuestion(agentId, result.MissingSlots.ToDictionary(x => x, x => (object)x));
        }

        return result;
    }

    private async Task FallbackExtractSlots(string agentId, string userMessage, SlotFillingResult result)
    {
        // 根据agentId使用不同的槽位提取策略
        switch (agentId)
        {
            case "pizza-order-agent":
                ExtractPizzaSlots(userMessage, result);
                break;
            case "restaurant-booking-agent":
                ExtractRestaurantSlots(userMessage, result);
                break;
            case "weather-query-agent":
                ExtractWeatherSlots(userMessage, result);
                break;
        }
    }

    private void ExtractPizzaSlots(string message, SlotFillingResult result)
    {
        // 提取披萨尺寸
        if (message.ToLower().Contains("small")) result.ExtractedSlots["size"] = "small";
        if (message.ToLower().Contains("medium")) result.ExtractedSlots["size"] = "medium";
        if (message.ToLower().Contains("large")) result.ExtractedSlots["size"] = "large";

        // 提取配料
        var toppings = new List<string>();
        if (message.ToLower().Contains("cheese")) toppings.Add("cheese");
        if (message.ToLower().Contains("pepperoni")) toppings.Add("pepperoni");
        if (message.ToLower().Contains("mushroom")) toppings.Add("mushroom");
        if (toppings.Count > 0) result.ExtractedSlots["toppings"] = toppings;

        // 提取地址
        if (message.ToLower().Contains("address"))
        {
            var addressMatch = System.Text.RegularExpressions.Regex.Match(message, @"address[:\s]+([^,.]+)");
            if (addressMatch.Success)
            {
                result.ExtractedSlots["address"] = addressMatch.Groups[1].Value.Trim();
            }
        }

        // 提取电话号码
        var phoneMatch = System.Text.RegularExpressions.Regex.Match(message, @"\b\d{3}[-.]?\d{3}[-.]?\d{4}\b");
        if (phoneMatch.Success)
        {
            result.ExtractedSlots["phone"] = phoneMatch.Value;
        }

        // 确定缺失的必需槽位
        if (!result.ExtractedSlots.ContainsKey("size")) result.MissingSlots.Add("size");
        if (!result.ExtractedSlots.ContainsKey("toppings")) result.MissingSlots.Add("toppings");
        if (!result.ExtractedSlots.ContainsKey("address")) result.MissingSlots.Add("address");
    }

    private void ExtractRestaurantSlots(string message, SlotFillingResult result)
    {
        // 提取餐厅名称
        if (message.ToLower().Contains("restaurant"))
        {
            var restaurantMatch = System.Text.RegularExpressions.Regex.Match(message, @"restaurant[:\s]+([^,.]+)");
            if (restaurantMatch.Success)
            {
                result.ExtractedSlots["restaurant_name"] = restaurantMatch.Groups[1].Value.Trim();
            }
        }

        // 提取日期
        var dateMatch = System.Text.RegularExpressions.Regex.Match(message, @"\b\d{1,2}[\/\-]\d{1,2}[\/\-]\d{2,4}\b");
        if (dateMatch.Success)
        {
            result.ExtractedSlots["date"] = dateMatch.Value;
        }

        // 提取时间
        var timeMatch = System.Text.RegularExpressions.Regex.Match(message, @"\b\d{1,2}:\d{2}\s*(AM|PM|am|pm)?\b");
        if (timeMatch.Success)
        {
            result.ExtractedSlots["time"] = timeMatch.Value;
        }

        // 提取人数
        var peopleMatch = System.Text.RegularExpressions.Regex.Match(message, @"(\d+)\s*people");
        if (peopleMatch.Success)
        {
            result.ExtractedSlots["number_of_people"] = int.Parse(peopleMatch.Groups[1].Value);
        }

        // 确定缺失的必需槽位
        if (!result.ExtractedSlots.ContainsKey("restaurant_name")) result.MissingSlots.Add("restaurant_name");
        if (!result.ExtractedSlots.ContainsKey("date")) result.MissingSlots.Add("date");
        if (!result.ExtractedSlots.ContainsKey("time")) result.MissingSlots.Add("time");
        if (!result.ExtractedSlots.ContainsKey("number_of_people")) result.MissingSlots.Add("number_of_people");
    }

    private void ExtractWeatherSlots(string message, SlotFillingResult result)
    {
        // 提取地点
        if (message.ToLower().Contains("in "))
        {
            var locationMatch = System.Text.RegularExpressions.Regex.Match(message, @"in\s+([^,.?]+)");
            if (locationMatch.Success)
            {
                result.ExtractedSlots["location"] = locationMatch.Groups[1].Value.Trim();
            }
        }

        // 提取日期
        if (message.ToLower().Contains("today")) result.ExtractedSlots["date"] = "today";
        if (message.ToLower().Contains("tomorrow")) result.ExtractedSlots["date"] = "tomorrow";
        
        var dateMatch = System.Text.RegularExpressions.Regex.Match(message, @"\b\d{1,2}[\/\-]\d{1,2}[\/\-]\d{2,4}\b");
        if (dateMatch.Success)
        {
            result.ExtractedSlots["date"] = dateMatch.Value;
        }

        // 确定缺失的必需槽位
        if (!result.ExtractedSlots.ContainsKey("location")) result.MissingSlots.Add("location");
    }

    public Task<bool> ValidateSlots(string agentId, Dictionary<string, object> slots)
    {
        // 根据agentId验证槽位数据的有效性
        switch (agentId)
        {
            case "pizza-order-agent":
                return Task.FromResult(ValidatePizzaSlots(slots));
            case "restaurant-booking-agent":
                return Task.FromResult(ValidateRestaurantSlots(slots));
            case "weather-query-agent":
                return Task.FromResult(ValidateWeatherSlots(slots));
            default:
                return Task.FromResult(true);
        }
    }

    private bool ValidatePizzaSlots(Dictionary<string, object> slots)
    {
        if (!slots.ContainsKey("size")) return false;
        if (!slots.ContainsKey("toppings")) return false;
        if (!slots.ContainsKey("address")) return false;
        
        var size = slots["size"]?.ToString();
        return size == "small" || size == "medium" || size == "large";
    }

    private bool ValidateRestaurantSlots(Dictionary<string, object> slots)
    {
        if (!slots.ContainsKey("restaurant_name")) return false;
        if (!slots.ContainsKey("date")) return false;
        if (!slots.ContainsKey("time")) return false;
        if (!slots.ContainsKey("number_of_people")) return false;
        
        return true;
    }

    private bool ValidateWeatherSlots(Dictionary<string, object> slots)
    {
        return slots.ContainsKey("location");
    }

    public async Task<string> GenerateFollowUpQuestion(string agentId, Dictionary<string, object> missingSlots)
    {
        string? question = null;
        
        try
        {
            // 使用豆包Provider生成智能追问问题
            var doubaoProvider = _serviceProvider.GetRequiredService<DoubaoProvider>();
            question = await doubaoProvider.GenerateFollowUpQuestionAsync(agentId, missingSlots);
            
            if (!string.IsNullOrEmpty(question))
            {
                return question;
            }
        }
        catch (Exception ex)
        {
            // 如果豆包API调用失败，使用备用规则
        }

        // 备用规则
        string fallbackQuestion = agentId switch
        {
            "pizza-order-agent" => GeneratePizzaFollowUp(missingSlots),
            "restaurant-booking-agent" => GenerateRestaurantFollowUp(missingSlots),
            "weather-query-agent" => GenerateWeatherFollowUp(missingSlots),
            _ => "Could you please provide more information?"
        };

        return fallbackQuestion;
    }

    private string GeneratePizzaFollowUp(Dictionary<string, object> missingSlots)
    {
        if (missingSlots.ContainsKey("size"))
            return "What size of pizza would you like? (small, medium, or large)";
        if (missingSlots.ContainsKey("toppings"))
            return "What toppings would you like on your pizza? (cheese, pepperoni, mushroom, etc.)";
        if (missingSlots.ContainsKey("address"))
            return "What's your delivery address?";
        if (missingSlots.ContainsKey("phone"))
            return "What's your phone number for delivery contact?";
        
        return "Could you please provide more details about your pizza order?";
    }

    private string GenerateRestaurantFollowUp(Dictionary<string, object> missingSlots)
    {
        if (missingSlots.ContainsKey("restaurant_name"))
            return "Which restaurant would you like to book?";
        if (missingSlots.ContainsKey("date"))
            return "What date would you like to make the reservation?";
        if (missingSlots.ContainsKey("time"))
            return "What time would you prefer?";
        if (missingSlots.ContainsKey("number_of_people"))
            return "How many people will be dining?";
        
        return "Could you please provide more details about your reservation?";
    }

    private string GenerateWeatherFollowUp(Dictionary<string, object> missingSlots)
    {
        if (missingSlots.ContainsKey("location"))
            return "Which location would you like to check the weather for?";
        if (missingSlots.ContainsKey("date"))
            return "Which day would you like to check the weather for?";
        
        return "Could you please specify the location for the weather query?";
    }
}
