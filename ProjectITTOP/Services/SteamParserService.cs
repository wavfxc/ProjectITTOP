using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using HtmlAgilityPack;
using ProjectITTOP.Models;

namespace ProjectITTOP.Services
{
    public class SteamParserService
    {
        private readonly HttpClient _httpClient;

        public SteamParserService()
        {
            _httpClient = new HttpClient();
            // Установка заголовка для корректного отображения региональных настроек Steam
            _httpClient.DefaultRequestHeaders.Add("Accept-Language", "ru-RU,ru;q=0.9,en-US;q=0.8,en;q=0.7");
        }

        public async Task<List<SteamGame>> GetDiscountsAsync(string countryCode)
        {
            var games = new List<SteamGame>();
            // Параметр &cc меняет регион магазина Steam
            string url = $"https://store.steampowered.com/search/?specials=1&cc={countryCode}";

            try
            {
                var html = await _httpClient.GetStringAsync(url);
                var doc = new HtmlDocument();
                doc.LoadHtml(html);

                var nodes = doc.DocumentNode.SelectNodes("//a[contains(@class, 'search_result_row')]");

                if (nodes != null)
                {
                    foreach (var node in nodes)
                    {
                        var titleNode = node.SelectSingleNode(".//span[@class='title']");
                        var imgNode = node.SelectSingleNode(".//div[contains(@class, 'search_capsule')]/img");
                        var discountNode = node.SelectSingleNode(".//div[contains(@class, 'discount_pct')]");
                        var originalPriceNode = node.SelectSingleNode(".//div[contains(@class, 'discount_original_price')]");
                        var finalPriceNode = node.SelectSingleNode(".//div[contains(@class, 'discount_final_price')]");
                        var storeUrl = node.GetAttributeValue("href", "");

                        if (titleNode != null && discountNode != null)
                        {
                            string title = titleNode.InnerText.Trim();
                            string discountText = discountNode.InnerText.Trim();
                            string currentPriceText = finalPriceNode?.InnerText.Trim() ?? "";

                            // Извлекаем процент скидки в виде числа
                            int.TryParse(discountText.Replace("-", "").Replace("%", ""), out int discountVal);

                            // Очищаем строку цены, оставляя только цифры и разделители для парсинга в double
                            string digitsOnly = new string(currentPriceText.Where(c => char.IsDigit(c) || c == ',' || c == '.').ToArray());
                            double.TryParse(digitsOnly.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out double priceVal);

                            games.Add(new SteamGame
                            {
                                Title = title,
                                ImageUrl = imgNode?.GetAttributeValue("src", ""),
                                DiscountPercent = discountText,
                                OriginalPrice = originalPriceNode?.InnerText.Trim(),
                                CurrentPrice = currentPriceText,
                                PriceValue = priceVal,
                                DiscountValue = discountVal,
                                StoreUrl = storeUrl
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка при парсинге Steam: {ex.Message}");
            }

            return games;
        }
    }
}