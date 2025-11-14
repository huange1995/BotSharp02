using BotSharp.Abstraction.Agents.Enums;
using BotSharp.Abstraction.Agents.Models;
using BotSharp.Abstraction.Conversations;
using BotSharp.Abstraction.Conversations.Models;
using BotSharp.Abstraction.Knowledges;
using BotSharp.Abstraction.Loggers;
using BotSharp.Abstraction.MLTasks;
using BotSharp.Abstraction.Routing;
using BotSharp.Abstraction.Templating;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace BotSharp.Plugin.IntentSlotDemo.Providers
{
    public class DoubaoProvider
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DoubaoProvider> _logger;
        private readonly string _apiKey;
        private readonly string _endpoint;

        public DoubaoProvider(IHttpClientFactory httpClientFactory, 
            IConfiguration configuration, 
            ILogger<DoubaoProvider> logger)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _logger = logger;
            _apiKey = _configuration["Doubao:ApiKey"] ?? "";
            _endpoint = _configuration["Doubao:Endpoint"] ?? "https://ark.cn-beijing.volces.com/api/v3";
        }

        public async Task<RoleDialogModel> ChatCompletion(Agent agent, List<RoleDialogModel> conversations)
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

            var messages = conversations.Select(x => new
            {
                role = x.Role,
                content = x.Content
            }).ToList();

            var requestBody = new
            {
                model = "doubao-pro-128k",
                messages = messages,
                temperature = 0.7,
                max_tokens = 1000
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync($"{_endpoint}/chat/completions", content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    var reply = result.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                    
                    return new RoleDialogModel("assistant", reply ?? "");
                }
                else
                {
                    _logger.LogError($"豆包API调用失败: {responseContent}");
                    return new RoleDialogModel("assistant", "抱歉，我现在无法处理您的请求。");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "豆包API调用异常");
                return new RoleDialogModel("assistant", "抱歉，我现在无法处理您的请求。");
            }
        }

        public async Task<string> GenerateTextAsync(string prompt, string agentId)
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_apiKey}");

            var requestBody = new
            {
                model = "doubao-pro-128k",
                messages = new[]
                {
                    new { role = "system", content = "你是一个智能助手，请根据用户输入提供准确的回答。" },
                    new { role = "user", content = prompt }
                },
                temperature = 0.7,
                max_tokens = 1000
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await client.PostAsync($"{_endpoint}/chat/completions", content);
                var responseContent = await response.Content.ReadAsStringAsync();
                
                if (response.IsSuccessStatusCode)
                {
                    var result = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    return result.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString() ?? "";
                }
                else
                {
                    _logger.LogError($"豆包API调用失败: {responseContent}");
                    return "抱歉，我现在无法处理您的请求。";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "豆包API调用异常");
                return "抱歉，我现在无法处理您的请求。";
            }
        }

        public async Task<bool> ClassifyIntentAsync(string userMessage, string[] possibleIntents)
        {
            var prompt = "请判断以下用户消息是否表达这些意图之一：" + string.Join(", ", possibleIntents) + 
                        "\n用户消息：\"" + userMessage + "\"\n\n请只回答\"是\"或\"否\"。";

            var result = await GenerateTextAsync(prompt, "intent-recognizer");
            return result.Contains("是");
        }

        public async Task<string> ClassifyIntentAsync(string userMessage)
        {
            var prompt = "请从以下意图中选择一个最匹配的，且只返回意图标识：\n" +
                         "可选意图：order_pizza, book_restaurant, query_weather, greeting, help\n" +
                         "用户消息：\"" + userMessage + "\"\n" +
                         "只输出以上之一，不要附加解释或其它文字。";

            var result = await GenerateTextAsync(prompt, "intent-recognizer");
            return (result ?? string.Empty).Trim();
        }

        public async Task<Dictionary<string, object>> ExtractSlotsAsync(string userMessage, string agentId, Dictionary<string, object> currentSlots)
        {
            string prompt;
            string currentSlotsJson = JsonSerializer.Serialize(currentSlots);
            
            if (agentId == "pizza-order-agent")
            {
                prompt = "从用户消息中提取披萨订购信息，返回JSON格式：\n" +
                        "用户消息：\"" + userMessage + "\"\n" +
                        "当前已知信息：" + currentSlotsJson + "\n\n" +
                        "提取以下信息:\n" +
                        "- size: 披萨尺寸 (small/medium/large)\n" +
                        "- toppings: 配料列表\n" +
                        "- address: 配送地址\n" +
                        "- phone: 电话号码\n\n" +
                        "返回格式：{\"slots\": {\"key\": \"value\"}}";
            }
            else if (agentId == "restaurant-booking-agent")
            {
                prompt = "从用户消息中提取餐厅预订信息，返回JSON格式：\n" +
                        "用户消息：\"" + userMessage + "\"\n" +
                        "当前已知信息：" + currentSlotsJson + "\n\n" +
                        "提取以下信息:\n" +
                        "- restaurant_name: 餐厅名称\n" +
                        "- date: 预订日期\n" +
                        "- time: 预订时间\n" +
                        "- number_of_people: 用餐人数\n" +
                        "- special_requests: 特殊要求\n\n" +
                        "返回格式：{\"slots\": {\"key\": \"value\"}}";
            }
            else if (agentId == "weather-query-agent")
            {
                prompt = "从用户消息中提取天气查询信息，返回JSON格式：\n" +
                        "用户消息：\"" + userMessage + "\"\n" +
                        "当前已知信息：" + currentSlotsJson + "\n\n" +
                        "提取以下信息:\n" +
                        "- location: 地点\n" +
                        "- date: 日期 (可选，默认为今天)\n\n" +
                        "返回格式：{\"slots\": {\"key\": \"value\"}}";
            }
            else
            {
                prompt = "从用户消息中提取关键信息: " + userMessage;
            }

            try
            {
                var result = await GenerateTextAsync(prompt, agentId);
                
                // 尝试解析JSON格式的响应
                if (result.Contains("slots"))
                {
                    var jsonMatch = System.Text.RegularExpressions.Regex.Match(result, "\\{.*\\}");
                    if (jsonMatch.Success)
                    {
                        var jsonDoc = JsonSerializer.Deserialize<JsonElement>(jsonMatch.Value);
                        var slots = jsonDoc.GetProperty("slots");
                        
                        var extractedSlots = new Dictionary<string, object>();
                        foreach (var property in slots.EnumerateObject())
                        {
                            extractedSlots[property.Name] = property.Value.ToString();
                        }
                        
                        return extractedSlots;
                    }
                }
                
                // 如果无法解析JSON，返回空字典
                return new Dictionary<string, object>();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "槽位提取失败");
                return new Dictionary<string, object>();
            }
        }

        public async Task<string> GenerateFollowUpQuestionAsync(string agentId, Dictionary<string, object> missingSlots)
        {
            if (!missingSlots.Any())
                return "";

            string prompt;
            string missingSlotsText = string.Join(", ", missingSlots.Keys);
            
            if (agentId == "pizza-order-agent")
            {
                prompt = "用户订购披萨时缺少以下信息：" + missingSlotsText + 
                        "\n请生成一个自然、友好的追问，询问这些缺失的信息。\n" +
                        "要求：语气友好，问题简洁明了，中文回答。";
            }
            else if (agentId == "restaurant-booking-agent")
            {
                prompt = "用户预订餐厅时缺少以下信息：" + missingSlotsText + 
                        "\n请生成一个自然、友好的追问，询问这些缺失的信息。\n" +
                        "要求：语气友好，问题简洁明了，中文回答。";
            }
            else if (agentId == "weather-query-agent")
            {
                prompt = "用户查询天气时缺少以下信息：" + missingSlotsText + 
                        "\n请生成一个自然、友好的追问，询问这些缺失的信息。\n" +
                        "要求：语气友好，问题简洁明了，中文回答。";
            }
            else
            {
                prompt = "用户缺少以下信息：" + missingSlotsText + 
                        "\n请生成一个自然、友好的追问，询问这些缺失的信息。\n" +
                        "要求：语气友好，问题简洁明了，中文回答。";
            }

            return await GenerateTextAsync(prompt, agentId);
        }

        public Task<bool> GetNextInstruction()
        {
            return Task.FromResult(true);
        }

        public Task<RoleDialogModel> GetNextInstruction(Agent agent, List<RoleDialogModel> conversations)
        {
            return Task.FromResult(new RoleDialogModel("assistant", "继续处理"));
        }
    }
}
