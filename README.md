# راهکار (Rahkar)

سامانه اعطای تسهیلات مالی

## ساختار

| مسیر | توضیح |
|------|--------|
| `backend/` | API و لایه‌های Domain / Application / Infrastructure |
| `frontend/` | اپ مشتری Blazor (RCL + Server + WASM) |
| `frontend-admin/` | پنل ادمین Blazor (RCL + Server + WASM) |

## اجرا

```bash
# API
dotnet run --project backend/src/Rahkar.Api

# فرانت مشتری
dotnet run --project frontend/Rahkar.BlazorServer

# پنل ادمین
dotnet run --project frontend-admin/Rahkar.Admin.Server
```

API پیش‌فرض: `http://localhost:5080`

## مستندات

| فایل | توضیح |
|------|--------|
| [TECHNICAL.md](TECHNICAL.md) | معماری و نمای کلی فنی |
| [docs/database-and-wizard.md](docs/database-and-wizard.md) | جداول دیتابیس + User Story ویزارد و طرح‌ها |
| [docs/wizard-process-walkthrough.md](docs/wizard-process-walkthrough.md) | روایت کامل ویزارد با کوئری و داده Seed |
| [docs/architecture-simplification.md](docs/architecture-simplification.md) | ساده‌سازی طرح / بسته اعتبارسنجی / گروه مدارک |

