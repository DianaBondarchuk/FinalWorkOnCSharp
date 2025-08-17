using System.Text.Json;
using System.Text;
using System.Transactions;

namespace FinalWorkOnCSharp
{
    //Тип словника
    enum DictionaryType
    {
        EngUkr = 1,
        UkrEng = 2
    }
    
    //Запис словника
    class Entry
    {
        public string Word { get; set; }
        public List<string> Translations { get; set; }

        public Entry() { }

        public Entry(string word, params string[] translations)
        {
            Word = word;
            Translations = new List<string>(translations ?? Array.Empty<string>());
        }

        public override string ToString()
        {
            return $"Word: {Word}\nTranslations: {string.Join(", ", Translations)}";
        }
    }

    //Основний клас словника
    class BilingualDictionary
    {
        DictionaryType type;
        Dictionary<string, List<string>> data;

        public DictionaryType Type => type;
        public int Count => data.Count;

        public BilingualDictionary(DictionaryType type)
        {
            this.type = type;
            data = new Dictionary<string, List<string>>(StringComparer.InvariantCultureIgnoreCase);
        }

        public List<string> this[string word]
        {
            get
            {
                if (string.IsNullOrWhiteSpace(word))
                    throw new ArgumentException("Word is empty.");
                return data.TryGetValue(word, out var list) ? new List<string>(list) : null;
            }
        }

        public void AddWord(string word, params string[] translations)
        {
            word = word?.Trim();
            translations = translations?.Select(t => t.Trim()).ToArray() ?? Array.Empty<string>();

            if (string.IsNullOrWhiteSpace(word))
                throw new ArgumentException("Word is empty.");

            if (translations == null || translations.Length == 0)
                throw new ArgumentException("Need at least one translation.");

            if (!data.TryAdd(word, new List<string>(translations)))
                throw new InvalidOperationException("This word already exists.");
        }

        public void AddTranslation(string word, string translation)
        {
            word = word?.Trim();
            translation = translation?.Trim();

            if (string.IsNullOrWhiteSpace(word) || string.IsNullOrWhiteSpace(translation))
                throw new ArgumentException("Word or translation is empty.");

            if (!data.TryGetValue(word, out var list))
                throw new KeyNotFoundException("Word not found.");

            if (list.Contains(translation))
                throw new InvalidOperationException("This translation already exists.");

            list.Add(translation);
        }

        public void ReplaceWord(string oldWord, string newWord)
        {
            oldWord = oldWord?.Trim();
            newWord = newWord?.Trim();

            if (!data.TryGetValue(oldWord, out var list))
                throw new KeyNotFoundException("Old word not found.");

            if (data.ContainsKey(newWord))
                throw new InvalidOperationException("New word already exists.");

            data.Remove(oldWord);
            data[newWord] = list;
        }

        public void ReplaceTranslation(string word, string oldTranslation, string newTranslation)
        {
            word = word?.Trim();
            oldTranslation = oldTranslation?.Trim();
            newTranslation = newTranslation?.Trim();

            if (!data.TryGetValue(word, out var list))
                throw new KeyNotFoundException("Word not found.");

            int i = list.IndexOf(oldTranslation);
            if (i == -1)
                throw new KeyNotFoundException("Old translation not found.");

            if (list.Contains(newTranslation))
                throw new InvalidOperationException("New translation already exists.");

            list[i] = newTranslation;
        }

        public void RemoveWord(string word)
        {
            word = word?.Trim();
            if (!data.Remove(word))
                throw new KeyNotFoundException("Word not found.");
        }

        public void RemoveTranslation(string word, string translation)
        {
            word = word?.Trim();
            translation = translation?.Trim();

            if (!data.TryGetValue(word, out var list))
                throw new KeyNotFoundException("Word not found.");

            if (list.Count <= 1)
                throw new InvalidOperationException("Cannot remove the last translation.");

            if (!list.Remove(translation))
                throw new KeyNotFoundException("Translation not found.");
        }

        public List<string> Find(string word)
        {
            word = word?.Trim();
            var res = this[word];
            if (res == null)
                throw new KeyNotFoundException("Word not found.");
            return res;
        }

        public void Print()
        {
            Console.WriteLine($"------ Dictionary : {Type} ------");
            foreach (var kv in data)
            {
                Console.WriteLine($"Word: {kv.Key}");
                Console.WriteLine($"Translations: {string.Join(", ", kv.Value)}");
                Console.WriteLine(new string('-', 30));
            }
            Console.WriteLine($"Total words: {Count}\n");
        }

        public void SaveToFile(string path)
        {
            var model = new PersistModel { Type = Type, Items = new List<Entry>() };
            foreach (var kv in data)
                model.Items.Add(new Entry(kv.Key, kv.Value.ToArray()));

            var json = JsonSerializer.Serialize(model, new JsonSerializerOptions { WriteIndented = true });
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public static BilingualDictionary LoadFromFile(string path)
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            var model = JsonSerializer.Deserialize<PersistModel>(json) ?? throw new InvalidDataException("Wrong file format.");

            var dict = new BilingualDictionary(model.Type);
            foreach (var e in model.Items)
                dict.AddWord(e.Word, e.Translations?.ToArray() ?? Array.Empty<string>());
            return dict;
        }

        public void ExportWord(string word, string path)
        {
            var entry = new Entry(word, Find(word).ToArray());
            var json = JsonSerializer.Serialize(entry, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public class PersistModel
        {
            public DictionaryType Type { get; set; }
            public List<Entry> Items { get; set; }
        }

        public class AllDictionaries
        {
            public List<PersistModel> Dictionaries { get; set; } = new();
        }

        public List<BilingualDictionary> LoadAll(string path)
        {
            var json = File.ReadAllText(path, Encoding.UTF8);
            var all = JsonSerializer.Deserialize<AllDictionaries>(json) ?? throw new InvalidDataException("Wrong file format.");
            var list = new List<BilingualDictionary>();
            foreach (var model in all.Dictionaries)
            {
                var dict = new BilingualDictionary(model.Type);
                foreach (var e in model.Items) dict.AddWord(e.Word, e.Translations?.ToArray() ?? Array.Empty<string>());
                list.Add(dict);
            }
            return list;
        }

        public void SaveAll(List<BilingualDictionary> allDicts, string path)
        {
            var all = new AllDictionaries();
            foreach (var d in allDicts)
            {
                var model = new PersistModel
                {
                    Type = d.Type,
                    Items = d.data.Select(kv => new Entry(kv.Key, kv.Value.ToArray())).ToList()
                };
                all.Dictionaries.Add(model);
            }
            var json = JsonSerializer.Serialize(all, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(path, json, Encoding.UTF8);
        }
    }

    class DictionaryApp
    {
        private List<BilingualDictionary> allDicts = new();
        private const string DefaultDataDir = "data";
        private const string DefaultFile = "dictionary.json";

        public void Run()
        {
            Console.InputEncoding = Encoding.UTF8;
            Console.OutputEncoding = Encoding.UTF8;

            EnsureFolder();
            string path = Path.Combine(DefaultDataDir, DefaultFile);

            if (File.Exists(path))
            {
                var tempDict = new BilingualDictionary(DictionaryType.EngUkr);
                allDicts = tempDict.LoadAll(path);
            }

            while (true)
            {
                try
                {
                    Console.WriteLine("=== Головне меню ===");
                    Console.WriteLine("1 - Створити словник");
                    Console.WriteLine("2 - Завантажити словник");
                    Console.WriteLine("3 - Зберегти словник");
                    Console.WriteLine("4 - Робота зі словником");
                    Console.WriteLine("0 - Вихід");
                    Console.Write("Вибір: ");
                    var choice = Console.ReadLine();
                    Console.WriteLine();

                    switch (choice)
                    {
                        case "1":
                            var dict = CreateDictionary();
                            allDicts.Add(dict);
                            Submenu(dict);
                            break;
                        case "2":
                            LoadDictionary();
                            break;
                        case "3":
                            SaveAllDictionaries(path);
                            break;
                        case "4":
                            var dictToWork = SelectDictionary();
                            if (dictToWork != null) Submenu(dictToWork);
                            break;
                        case "0":
                            Console.WriteLine("Дякую, що скористувалися моєю програмою. Вдалого дня!!!!");
                            return;
                        default:
                            Console.WriteLine("Невірний вибір.\n");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Помилка] {ex.Message}\n");
                }
            }
        }
        private void EnsureFolder() => Directory.CreateDirectory(DefaultDataDir);

        private BilingualDictionary CreateDictionary()
        {
            while (true)
            {
                Console.WriteLine("1 - Англо-український");
                Console.WriteLine("2 - Українсько-англійський");
                Console.Write("Вибір: ");
                var choice = Console.ReadLine();

                if (choice == "1") return new BilingualDictionary(DictionaryType.EngUkr);
                if (choice == "2") return new BilingualDictionary(DictionaryType.UkrEng);

                Console.WriteLine("Невірний тип словника. Спробуйте ще раз.\n");
            }
        }

        private void LoadDictionary()
        {
            string path = Path.Combine(DefaultDataDir, DefaultFile);
            if (!File.Exists(path))
            {
                Console.WriteLine("Файл не знайдено.\n");
                return;
            }

            var tempDict = new BilingualDictionary(DictionaryType.EngUkr);
            allDicts = tempDict.LoadAll(path);

            for (int i = 0; i < allDicts.Count; i++)
            {
                Console.WriteLine($"Словник {i + 1}: {allDicts[i].Type}");
                allDicts[i].Print();
            }

            Console.WriteLine("Словники завантажено.\n");
        }


        private void SaveAllDictionaries(string path)
        {
            if (!allDicts.Any()) { Console.WriteLine("Немає словників для збереження.\n"); return; }
            var tempDict = new BilingualDictionary(DictionaryType.EngUkr);
            tempDict.SaveAll(allDicts, path);
            Console.WriteLine("Усі словники збережено.\n");
        }

        private BilingualDictionary SelectDictionary()
        {
            if (!allDicts.Any()) { Console.WriteLine("Словників ще немає.\n"); return null; }
            for (int i = 0; i < allDicts.Count; i++)
            {
                Console.WriteLine($"{i + 1} - {allDicts[i].Type}, слів: {allDicts[i].Count}");
            }
            Console.Write("Виберіть номер словника: ");
            if (int.TryParse(Console.ReadLine(), out int index) && index >= 1 && index <= allDicts.Count)
                return allDicts[index - 1];

            Console.WriteLine("Невірний номер.\n");
            return null;
        }

        private void Submenu(BilingualDictionary dict)
        {
            while (true)
            {
                Console.WriteLine("--- Робота зі словником ---");
                Console.WriteLine("1 - Додати слово");
                Console.WriteLine("2 - Додати переклад");
                Console.WriteLine("3 - Замінити слово");
                Console.WriteLine("4 - Замінити переклад");
                Console.WriteLine("5 - Видалити слово");
                Console.WriteLine("6 - Видалити переклад");
                Console.WriteLine("7 - Пошук перекладу");
                Console.WriteLine("8 - Експортувати слово");
                Console.WriteLine("9 - Показати словник");
                Console.WriteLine("0 - Назад");
                Console.Write("Вибір: ");
                var choice = Console.ReadLine();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": AddWord(dict); break;
                    case "2": AddTranslation(dict); break;
                    case "3": ReplaceWord(dict); break;
                    case "4": ReplaceTranslation(dict); break;
                    case "5": RemoveWord(dict); break;
                    case "6": RemoveTranslation(dict); break;
                    case "7": FindWord(dict); break;
                    case "8": ExportWord(dict); break;
                    case "9": dict.Print(); break;
                    case "0": return;
                    default: Console.WriteLine("Невірний пункт.\n"); break;
                }
            }
        }

        private void AddWord(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Переклади через кому: ");
            var tr = Console.ReadLine()?.Split(',', StringSplitOptions.RemoveEmptyEntries);
            dict.AddWord(w, tr ?? Array.Empty<string>());
            Console.WriteLine("Додано.\n");
        }

        private void AddTranslation(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Новий переклад: ");
            var tr = Console.ReadLine();
            dict.AddTranslation(w, tr);
            Console.WriteLine("Переклад додано.\n");
        }

        private void ReplaceWord(BilingualDictionary dict)
        {
            Console.Write("Старе слово: ");
            var oldW = Console.ReadLine();
            Console.Write("Нове слово: ");
            var newW = Console.ReadLine();
            dict.ReplaceWord(oldW, newW);
            Console.WriteLine("Слово замінено.\n");
        }

        private void ReplaceTranslation(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Старий переклад: ");
            var oldT = Console.ReadLine();
            Console.Write("Новий переклад: ");
            var newT = Console.ReadLine();
            dict.ReplaceTranslation(w, oldT, newT);
            Console.WriteLine("Переклад замінено.\n");
        }

        private void RemoveWord(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            dict.RemoveWord(w);
            Console.WriteLine("Слово видалено.\n");
        }

        private void RemoveTranslation(BilingualDictionary dict)
        {
            Console.Write("Слово: ");
            var w = Console.ReadLine();
            Console.Write("Переклад для видалення: ");
            var tr = Console.ReadLine();
            dict.RemoveTranslation(w, tr);
            Console.WriteLine("Переклад видалено.\n");
        }

        private void FindWord(BilingualDictionary dict)
        {
            Console.Write("Слово для пошуку: ");
            var w = Console.ReadLine();
            try
            {
                var translations = dict.Find(w);
                Console.WriteLine($"Переклади: {string.Join(", ", translations)}\n");
            }
            catch (KeyNotFoundException ex)
            {
                Console.WriteLine($"{ex.Message}\n");
            }
        }

        private void ExportWord(BilingualDictionary dict)
        {
            Console.Write("Слово для експорту: ");
            var w = Console.ReadLine();
            string path = Path.Combine(DefaultDataDir, $"{w}.json");
            try
            {
                dict.ExportWord(w, path);
                Console.WriteLine($"Слово експортовано у файл: {path}\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Помилка: {ex.Message}\n");
            }
        }
    }


    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Ласкаво прошу до моєЇ програми!!!!\n");
            var app = new DictionaryApp();
            app.Run();
        }
    }
}