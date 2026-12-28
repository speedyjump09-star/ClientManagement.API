# ClientManagement.API

Порядок middleware у `Program.cs`:

1. `app.Map("/health", ...)` - перший, щоб `/health` завжди віддавав 200 ok навіть коли включений режим обслуговування.
2. `app.UseHttpLogging()` - вище `UseExceptionHandler()`, щоб у лозі був реальний статус (наприклад 404, а не 200).
3. `app.UseExceptionHandler()` - ловить помилки з усього, що йде нижче, і вертає ProblemDetails.
4. Maintenance mode (`app.Use(...)`) - нижче `/health` і вище `MapControllers()`, щоб при `Maintenance:Enabled = true` все крім `/health` отримувало 503 і `Retry-After: 60`.
5. `MapOpenApi()` / `UseSwaggerUI()` / `MapScalarApiReference()` - тільки для Development, щоб дивитись і тестити API.
6. `app.UseHttpsRedirection()` - перекидає HTTP на HTTPS до контролерів.
7. `app.UseRequestTimeouts()` - після `UseHttpsRedirection()`, щоб обривати повільні запити через 2 секунди з 504.
8. `app.UseResponseCompression()` - вище `MapControllers()`, щоб стискати відповіді (br) перед відправкою.
9. `app.UseAuthorization()` - перевірка доступу перед контролером.
10. `app.MapControllers()` - в самому кінці, запускає потрібний метод контролера.

Запуск: `dotnet run`
