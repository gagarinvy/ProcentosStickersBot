using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.InputFiles;
using Telegram.Bot.Types.ReplyMarkups;
using File = System.IO.File;

namespace ProcentosStickersBot.Service
{
    public class StickerController : IDisposable
    {
        private readonly int _userId;
        private readonly User _botUser;
        private readonly Dictionary<string, (string MainStickerId, string AccessUri)> _stickerInfo;

        public StickerController(TelegramBotClient botClient, 
            User botUser, 
            int userId, 
            Dictionary<string, (string MainStickerId, string AccessUri)> stickerInfo)
        {
            BotClient = botClient;
            _userId = userId;
            _botUser = botUser;
            _stickerInfo = stickerInfo;

            BotClient.OnMessage += Bot_OnMessage;
            BotClient.StartReceiving();
        }

        public void Dispose()
        {
            BotClient.StopReceiving();
        }

        public TelegramBotClient BotClient { get; }

        public async Task CreateNewStickerSetAsync(string name, string title, string fileId, string emojis)
        {
            await BotClient.CreateNewStickerSetAsync(_userId,
                    $"{name}_by_{_botUser.Username}",
                    title,
                    new InputOnlineFile(fileId),
                    emojis)
                .ConfigureAwait(false);
        }

        public async Task<StickerSet> GetStickerSetAsync(string name)
        {
            return await BotClient.GetStickerSetAsync($"{name}_by_{_botUser.Username}")
                .ConfigureAwait(false);
        }

        public async Task<string> GetStickerFileIdForImageAsync(string path)
        {
            using (var sticker = File.OpenRead(path))
            {
                var file = await BotClient.UploadStickerFileAsync(_userId, new InputFileStream(sticker, Path.GetFileNameWithoutExtension(path)))
                    .ConfigureAwait(false);

                return file.FileId;
            }
        }

        public async Task AddStickerToSetSetAsync(string name, string fileId, string emojis)
        {
            await BotClient.AddStickerToSetAsync(_userId, $"{name}_by_{_botUser.Username}", new InputOnlineFile(fileId), emojis)
                .ConfigureAwait(false);
        }

        public async Task DeleteStickerFromSetSetAsync(string stickerId)
        {
            await BotClient.DeleteStickerFromSetAsync(stickerId).ConfigureAwait(false);
        }

        private void Bot_OnMessage(object sender, Telegram.Bot.Args.MessageEventArgs e)
        {
            if (e.Message.Type != MessageType.Text)
            {
                return;
            }

            if (e.Message.Text == "/start")
            {
                var keyboard = new ReplyKeyboardMarkup
                {
                    Keyboard = new List<IEnumerable<KeyboardButton>> { _stickerInfo.Select(s => new KeyboardButton(s.Key)) },
                    ResizeKeyboard = true
                };

                BotClient.SendTextMessageAsync(e.Message.Chat.Id, 
                        "Выбери стикерпак из предложенных ниже!",
                        ParseMode.Default,
                        false,
                        false,
                        0,
                        keyboard)
                    .ConfigureAwait(false);
            }

            if (!_stickerInfo.ContainsKey(e.Message.Text))
            {
                return;
            }

            BotClient.SendStickerAsync(e.Message.Chat.Id, new InputOnlineFile(_stickerInfo[e.Message.Text].MainStickerId))
                .ConfigureAwait(false);

            BotClient.SendTextMessageAsync(e.Message.Chat.Id,
                    $"<a href=\"{_stickerInfo[e.Message.Text].AccessUri}_by_{_botUser.Username}\">А теперь тапни по этому сообщению ❤️</a>",
                    ParseMode.Html)
                .ConfigureAwait(false);
        }
    }
}
