using SecureFilesMvc.Web.Models.ThreatModel;

namespace SecureFilesMvc.Web.Services;

public sealed class ThreatCatalogService : IThreatCatalogService
{
    private static readonly IReadOnlyList<TrustBoundary> Boundaries =
    [
        new("TB-01", "Браузер → MVC/API", "Формы, multipart/form-data, API-запросы",
            ["HTTPS", "Анти-CSRF для MVC-форм", "Проверка входных данных"]),
        new("TB-02", "Приложение → файловое хранилище", "Содержимое и метаданные файлов",
            ["Имя файла создаёт сервер", "Проверка формата и размера", "Хранилище вне wwwroot"])
    ];

    private static readonly IReadOnlyList<Threat> Threats =
    [
        new("TH-01", StrideCategory.Tampering, "Подмена расширения",
            "Клиент меняет имя и MIME-заголовок, чтобы выдать исполняемый файл за изображение.",
            "TB-01", 8.0, ["Белый список типов", "Проверка сигнатуры содержимого"]),
        new("TH-02", StrideCategory.Tampering, "Выход за пределы хранилища",
            "Специальное имя файла используется для записи или чтения постороннего пути.",
            "TB-02", 9.0, ["Серверное GUID-имя", "Проверка полного пути"]),
        new("TH-03", StrideCategory.DenialOfService, "Загрузка чрезмерно большого файла",
            "Большой запрос расходует диск, память или пропускную способность.",
            "TB-01", 7.0, ["Лимиты тела запроса и файла", "Проверка длины потока"]),
        new("TH-04", StrideCategory.InformationDisclosure, "Публичный доступ к загруженному файлу",
            "Файл доступен напрямую как статический ресурс или по предсказуемому URL.",
            "TB-02", 7.5, ["Не хранить в wwwroot", "Скачивать через контроллер с авторизацией"])
    ];

    private static readonly IReadOnlyList<SecurityBacklogItem> Backlog =
    [
        new("SB-01", "TH-01", "Проверять расширение и содержимое", BacklogPriority.Critical,
            BacklogStatus.Done, "Сервер проверяет разрешённый формат и его сигнатуру."),
        new("SB-02", "TH-02", "Генерировать безопасные имена", BacklogPriority.Critical,
            BacklogStatus.Done, "Для физического файла используется случайный GUID."),
        new("SB-03", "TH-03", "Ограничить размер загрузки", BacklogPriority.High,
            BacklogStatus.Done, "Размер файла ограничен 10 МБ на уровне приложения и Kestrel."),
        new("SB-04", "TH-04", "Хранить файлы вне web root", BacklogPriority.High,
            BacklogStatus.Done, "Файл выдаётся только через серверный endpoint.")
    ];

    public IReadOnlyList<TrustBoundary> GetTrustBoundaries() => Boundaries;

    public IReadOnlyList<Threat> GetThreats() => Threats;

    public IReadOnlyList<SecurityBacklogItem> GetBacklog() => Backlog;
}
