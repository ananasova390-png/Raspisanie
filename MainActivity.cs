using System;
using System.Collections.Generic;
using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;

[assembly: UsesPermission("android.permission.USE_EXACT_ALARM")]
[assembly: UsesPermission("android.permission.RECEIVE_BOOT_COMPLETED")]

namespace Raspisanie;

[Activity(Label = "Расписание", MainLauncher = true)]
public class MainActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var text = new TextView(this) { Text = "📚 Приложение установлено!\n\nДобавь виджет «Расписание» на домашний экран.", TextSize = 20 };
        text.SetPadding(60, 200, 60, 60);
        SetContentView(text);
        ScheduleWidget.UpdateAll(this);
    }
}

[BroadcastReceiver(Label = "Расписание", Exported = true)]
[IntentFilter(new[] {
    "android.appwidget.action.APPWIDGET_UPDATE",
    "android.intent.action.BOOT_COMPLETED",
    "android.intent.action.TIME_SET",
    "android.intent.action.TIMEZONE_CHANGED",
    "android.intent.action.DATE_CHANGED"
})]
[MetaData("android.appwidget.provider", Resource = "@xml/widget_info")]
public class ScheduleWidget : AppWidgetProvider
{
    const string Tick = "raspisanie.TICK";

    static readonly (string From, string To)[] Times = { ("08:00", "08:40"), ("08:50", "09:30"), ("09:45", "10:25"), ("10:35", "11:15"), ("11:25", "12:05"), ("12:20", "13:00"), ("13:10", "13:50") };

    static readonly Dictionary<DayOfWeek, string[]> Days = new()
    {
        [DayOfWeek.Monday] = new[] { "Разговоры о важном", "Алгебра", "Физика", "Геометрия", "Английский язык", "Физкультура", "История" },
        [DayOfWeek.Tuesday] = new[] { "Обществознание", "Алгебра", "Литература", "Литература", "Литература", "Физика", "ОБЗР" },
        [DayOfWeek.Wednesday] = new[] { "Геометрия", "Геометрия", "Английский язык", "Химия", "Физика", "Физкультура", "География" },
        [DayOfWeek.Thursday] = new[] { "Физика", "История", "Русский язык", "Русский язык", "Индивидуальный проект", "Обществознание", "Информатика" },
        [DayOfWeek.Friday] = new[] { "Физика", "Физика", "Английский язык", "Алгебра", "Алгебра", "Вероятность и статистика", "Биология" },
    };

    static readonly Dictionary<DayOfWeek, string[]> Rooms = new()
    {
        [DayOfWeek.Monday] = new[] { "44", "44", "37", "44", "26а/43", "с/з", "31" },
        [DayOfWeek.Tuesday] = new[] { "31", "44", "31", "31", "31", "37", "34" },
        [DayOfWeek.Wednesday] = new[] { "44", "44", "26а/43", "35", "37", "с/з", "33" },
        [DayOfWeek.Thursday] = new[] { "37", "31", "31", "31", "31", "31", "44" },
        [DayOfWeek.Friday] = new[] { "37", "37", "26а/43", "44", "44", "44", "41" },
    };

    static readonly Dictionary<string, (string Emoji, string Hex)> Subjects = new()
    {
        ["Разговоры о важном"] = ("💬", "#FF9F68"),
        ["Алгебра"] = ("➗", "#7C8CFF"),
        ["Технология"] = ("🛠️", "#C0A080"),
        ["Геометрия"] = ("📐", "#4DA3FF"),
        ["Английский язык"] = ("🇬🇧", "#FF6B81"),
        ["Физкультура"] = ("⚽", "#FFC845"),
        ["Обществознание"] = ("⚖️", "#F78FD0"),
        ["Литература"] = ("📖", "#E8B4FF"),
        ["Физика"] = ("⚛️", "#35D0E0"),
        ["ОБЗР"] = ("🛡️", "#9CCC65"),
        ["Химия"] = ("🧪", "#3DDC97"),
        ["География"] = ("🌍", "#5CD65C"),
        ["История"] = ("🏛️", "#D9A66C"),
        ["Русский язык"] = ("✏️", "#FF8A5C"),
        ["Индивидуальный проект"] = ("💡", "#FFD93D"),
        ["Информатика"] = ("💻", "#8BE04E"),
        ["Вероятность и статистика"] = ("🎲", "#B58CFF"),
        ["Биология"] = ("🧬", "#2ED3A7"),
    };

    static readonly Dictionary<string, (string Dark, string Art)> Themes = new()
    {
        ["Разговоры о важном"] = ("#C2410C", "💭 ❤ 💬"),
        ["Алгебра"] = ("#3730A3", "x² √ π ∑"),
        ["Технология"] = ("#78502C", "⚙ 🔩 🔧"),
        ["Геометрия"] = ("#1D4ED8", "△ ○ □ ∠"),
        ["Английский язык"] = ("#9F1239", "ABC Hello"),
        ["Физкультура"] = ("#B45309", "🏀 🏐 🏃"),
        ["Обществознание"] = ("#9D174D", "👥 § 🏛"),
        ["Литература"] = ("#6B21A8", "📜 ✒ « »"),
        ["Физика"] = ("#0E7490", "E=mc² λ Ω"),
        ["ОБЗР"] = ("#3F6212", "⛑ 🧯 ⚠"),
        ["Химия"] = ("#047857", "H₂O ⚗ CO₂"),
        ["География"] = ("#166534", "🧭 ⛰ 🗺"),
        ["История"] = ("#854D0E", "🏺 ⚔ XVIII"),
        ["Русский язык"] = ("#C2410C", "Аа Ёё ?!"),
        ["Индивидуальный проект"] = ("#A16207", "🚀 ★ 📊"),
        ["Информатика"] = ("#3F6212", "</> 01 10 {}"),
        ["Вероятность и статистика"] = ("#6D28D9", "🎯 % 📈"),
        ["Биология"] = ("#0F766E", "🌿 🔬 🦠"),
    };

    static readonly string[] DayNames = { "Воскресенье", "Понедельник", "Вторник", "Среда", "Четверг", "Пятница", "Суббота" };

    public override void OnReceive(Context? context, Intent? intent)
    {
        base.OnReceive(context, intent);
        // После перезагрузки и изменения системного времени будильники могли
        // устареть или быть сброшены — пересчитываем расписание и таймер.
        if (context != null && intent?.Action != null)
        {
            var action = intent.Action;
            if (action == Tick ||
                action == Intent.ActionBootCompleted ||
                action == Intent.ActionTimeChanged ||
                action == Intent.ActionTimezoneChanged ||
                action == Intent.ActionDateChanged)
            {
                UpdateAll(context);
            }
        }
    }

    public override void OnUpdate(Context? context, AppWidgetManager? manager, int[]? ids) => UpdateAll(context!);

    public override void OnAppWidgetOptionsChanged(Context? context, AppWidgetManager? manager, int id, Bundle? options) => UpdateAll(context!);

    static DateTime At(DateTime day, string time) => day.Date + TimeSpan.Parse(time);

    public static void UpdateAll(Context context)
    {
        var manager = AppWidgetManager.GetInstance(context)!;
        var ids = manager.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(typeof(ScheduleWidget))));
        if (ids == null || ids.Length == 0) return;

        var now = DateTime.Now;

        // Ближайший учебный день, где ещё остались уроки
        var date = now.Date;
        while (!Days.ContainsKey(date.DayOfWeek) || At(date, Times[Days[date.DayOfWeek].Length - 1].To) <= now)
            date = date.AddDays(1);

        var lessons = Days[date.DayOfWeek];
        int current = 0;
        while (At(date, Times[current].To) <= now) current++;

        bool isNow = At(date, Times[current].From) <= now;
        var target = At(date, isNow ? Times[current].To : Times[current].From);
        var left = target - now;
        bool showTimer = true;

        string title = DayNames[(int)date.DayOfWeek];
        if (date == now.Date) title = "Сегодня · " + title;
        else if (date == now.Date.AddDays(1)) title = "Завтра · " + title;

        string footer = isNow ? "ИДЁТ УРОК · ДО ЗВОНКА" : "ДО НАЧАЛА УРОКА";

        foreach (var id in ids)
        {
            var options = manager.GetAppWidgetOptions(id)!;
            int w = options.GetInt(AppWidgetManager.OptionAppwidgetMinWidth, 330);
            int h = options.GetInt(AppWidgetManager.OptionAppwidgetMaxHeight, 330);
            if (w <= 0) w = 330;
            if (h <= 0) h = 330;

            var views = new RemoteViews(context.PackageName, Resource.Layout.widget);
            views.SetImageViewBitmap(Resource.Id.picture, Draw(context, w, h, title, footer, date, lessons, current, isNow, now));

            if (showTimer)
            {
                views.SetViewVisibility(Resource.Id.timer, ViewStates.Visible);
                views.SetChronometerCountDown(Resource.Id.timer, true);
                views.SetChronometer(Resource.Id.timer, SystemClock.ElapsedRealtime() + (long)left.TotalMilliseconds, null, true);
            }
            else views.SetViewVisibility(Resource.Id.timer, ViewStates.Gone);

            manager.UpdateAppWidget(id, views);
        }

        // Обновить виджет на следующем звонке или в полночь
        var next = target < now.Date.AddDays(1) ? target : now.Date.AddDays(1);
        Schedule(context, next.AddSeconds(1));
    }

    static void Schedule(Context context, DateTime when)
    {
        var intent = new Intent(context, typeof(ScheduleWidget));
        intent.SetAction(Tick);
        var pending = PendingIntent.GetBroadcast(context, 0, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
        var alarm = (AlarmManager)context.GetSystemService(Context.AlarmService)!;
        long ms = new DateTimeOffset(when).ToUnixTimeMilliseconds();
        // Android 12+ требует проверять доступность точных будильников.
        // Если разрешение недоступно, используем энергосберегающий fallback.
        if (OperatingSystem.IsAndroidVersionAtLeast(31) && alarm.CanScheduleExactAlarms())
        {
            alarm.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, ms, pending);
        }
        else if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            alarm.SetAndAllowWhileIdle(AlarmType.RtcWakeup, ms, pending);
        }
        else
        {
            alarm.Set(AlarmType.RtcWakeup, ms, pending);
        }
    }

    static Bitmap Draw(Context context, int w, int h, string title, string footer, DateTime date,
        string[] lessons, int current, bool isNow, DateTime now)
    {
        float density = context.Resources!.DisplayMetrics!.Density;
        var bitmap = Bitmap.CreateBitmap((int)(w * density), (int)(h * density), Bitmap.Config.Argb8888!)!;
        var canvas = new Canvas(bitmap);
        canvas.Scale(density, density);
        var paint = new Paint(PaintFlags.AntiAlias);

        // Фон
        paint.SetShader(new LinearGradient(0, 0, 0, h, Color.ParseColor("#1B1E32"), Color.ParseColor("#0E101A"), Shader.TileMode.Clamp!));
        canvas.DrawRoundRect(0, 0, w, h, 24, 24, paint);
        paint.SetShader(null);

        void Text(string s, float x, float y, float size, Color color, bool bold, float maxWidth = 0)
        {
            paint.Color = color;
            paint.TextSize = size;
            paint.SetTypeface(bold ? Typeface.DefaultBold : Typeface.Default);
            float width = paint.MeasureText(s);
            if (maxWidth > 0 && width > maxWidth) paint.TextSize = size * maxWidth / width;
            canvas.DrawText(s, x, y, paint);
        }

        var gray = Color.ParseColor("#9AA0B4");

        // Большая карточка текущего или следующего урока
        var name = lessons[current];
        var main = Subjects[name];
        var theme = Themes[name];
        var card = new Android.Graphics.Path();
        card.AddRoundRect(8, 8, w - 8, 80, 16, 16, Android.Graphics.Path.Direction.Cw!);
        canvas.Save();
        canvas.ClipPath(card);
        paint.Color = Color.White;
        paint.SetShader(new LinearGradient(8, 8, w - 8, 80, Color.ParseColor(theme.Dark), Color.ParseColor("#171A2B"), Shader.TileMode.Clamp!));
        canvas.DrawRect(8, 8, w - 8, 80, paint);
        paint.SetShader(null);
        paint.TextAlign = Paint.Align.Right;
        Text(theme.Art, w - 16, 73, 20, Color.Argb(55, 255, 255, 255), true, w * 0.32f);
        paint.TextAlign = Paint.Align.Left;
        canvas.Restore();

        Text(footer, 18, 25, 9, Color.Argb(210, 255, 255, 255), true, w - 150);
        Text(main.Emoji + " " + name, 18, 50, 17, Color.White, true, w - 150);
        Text((current + 1) + " урок · " + Times[current].From + "–" + Times[current].To + " · каб. " + Rooms[date.DayOfWeek][current] + " · " + DayNames[(int)date.DayOfWeek], 18, 70, 11, Color.Argb(220, 255, 255, 255), false, w * 0.64f);

        // Список уроков, у каждого свой цвет и узор
        float top = 86;
        float step = Math.Min(38f, (h - top - 6) / 7f);
        float row = step - 3;
        float font = Math.Min(13f, row * 0.55f);

        bool narrow = w < 320; // размер 3x4

        for (int i = 0; i < lessons.Length; i++)
        {
            var (emoji, hex) = Subjects[lessons[i]];
            var color = Color.ParseColor(hex);
            bool done = At(date, Times[i].To) <= now;
            bool active = i == current;
            float y = top + i * step;
            float baseline = y + row / 2 + font * 0.36f;

            paint.Color = Color.White;
            paint.SetShader(new LinearGradient(10, y, w - 10, y, Color.Argb(active ? 140 : 55, color.R, color.G, color.B), Color.Argb(active ? 45 : 8, color.R, color.G, color.B), Shader.TileMode.Clamp!));
            canvas.DrawRoundRect(10, y, w - 10, y + row, 9, 9, paint);
            paint.SetShader(null);
            paint.Color = color;
            canvas.DrawRoundRect(10, y + 4, 14, y + row - 4, 2, 2, paint);

            paint.TextAlign = Paint.Align.Right;
            if (!narrow) Text(Themes[lessons[i]].Art, w - 104, baseline, font * 0.8f, Color.Argb(45, 255, 255, 255), false, 56);
            Text(narrow ? Times[i].From : Times[i].From + "–" + Times[i].To, w - 18, baseline, font * 0.85f, done ? gray : color, active);
            paint.TextAlign = Paint.Align.Left;

            Text(done ? "✅" : emoji, 21, baseline, font, Color.White, false);
            Text(lessons[i], 45, baseline, font, done ? gray : Color.White, active, narrow ? w - 45 - 58 : w - 45 - 164);
        }

        return bitmap;
    }
}
