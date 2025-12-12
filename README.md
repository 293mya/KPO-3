# Plagiarism Checker - Сервис для обнаружения плагиата(Микросервисная архитектура)
## Майя Рабинович 243

## Описание

Система для проверки работ студентов на плагиат с использованием микросервисной архитектуры.
Система состоит из трех основных сервисов, взаимодействующих через API Gateway.



## Архитектура системы

```
┌─────────────────────────────────────────────────────┐
│            Клиент (Postman, Browser)                │
└──────────────────┬──────────────────────────────────┘
                   │
                   ▼
         ┌─────────────────────┐
         │   API Gateway       │ (5100)
         │  Маршрутизатор      │
         └────┬────────┬───────┘
              │        │
       ┌──────┘        └──────┐
       │                      │
       ▼                      ▼
┌──────────────────┐  ┌──────────────────────┐
│  File Storing    │  │  File Analysis       │
│  Service (5101)  │  │  Service (5102)      │
│                  │  │                      │
│ • Сохранение     │  │ • Анализ на плагиат  │
│ • Хранение файлов│  │ • Сравнение текстов  │
│ • works.db       │  │ • analysis.db        │
└──────────────────┘  └──────────────────────┘
```

---

## Алгоритм определения плагиата

### Метод: Коэффициент Жаккара (Jaccard Similarity)

**Формула:**
```
J(A, B) = |A ∩ B| / |A ∪ B|

где:
- A, B = множества слов в текстах
- |A ∩ B| = количество пересекающихся слов
- |A ∪ B| = количество всех уникальных слов
```

**Пороговое значение:** 30% совпадения = плагиат обнаружен

### Процесс анализа:

1. **Нормализация текста**
   - Приведение к нижнему регистру
   - Удаление лишних пробелов
   - Удаление пунктуации

2. **Извлечение ключевых слов**
   - Удаление стоп-слов (and, the, в, и, т.д.)
   - Сохранение только слов длиной > 2 символов
   - Top 50 наиболее частых слов

3. **Сравнение с предыдущими работами**
   - Вычисление коэффициента Жаккара
   - Определение совпадающих фраз
   - Расчет процента плагиата

---

## Запуск через Docker Compose

Установите docker и запустите docker 1сервис или docker desktop

### Сборка и запуск:

```bash
# 1. Собрать образы и запустить контейнеры
docker compose up --build -d

# 2. Проверить статус сервисов
docker compose ps

# 3. Просмотреть логи
docker compose logs -f

# 4. Остановить сервисы
docker compose down

# 5. Остановить и удалить все данные
docker compose down -v
```

---

## Локальный запуск без контейнеров

```bash
# 1. Перейти в папку проекта
cd plagiarism-checker

# 2. Восстановить зависимости
dotnet restore

# 3. Открыть 3 терминала и запустить каждый сервис:

# Терминал 1: File Storing Service
cd FileStoringService
dotnet run --urls "http://localhost:5101"

# Терминал 2: File Analysis Service
cd FileAnalysisService
dotnet run --urls "http://localhost:5102"

# Терминал 3: API Gateway
cd APIGateway
dotnet run --urls "http://localhost:5100"

# Терминал 4: Проверить здоровье
curl http://localhost:5100/api/health
```

---

## API

### API Gateway (5100)

| Method | Endpoint | Описание |
|--------|----------|---------|
| GET | `/api/health` | Проверка здоровья системы |
| POST | `/api/works/submit` | Сдать работу |
| POST | `/api/files/upload` | Загрузить файл |
| GET | `/api/works/{id}/reports` | Получить отчет |
| GET | `/api/analysis/{id}/status` | Статус анализа |
| GET | `/api/reports/{id}/word-cloud` | Облако слов |
| GET | `/api/reports/assignment/{id}` | Отчеты по заданию |

### File Storing Service (5101)

| Method | Endpoint | Описание |
|--------|----------|---------|
| GET | `/api/health` | Проверка здоровья |
| POST | `/api/works/submit` | Сдать работу |
| POST | `/api/files/upload` | Загрузить файл |
| GET | `/api/works/{id}` | Получить работу |
| GET | `/api/files/{id}/download` | Скачать файл |
| GET | `/api/works/student/{id}` | Работы студента |
| GET | `/api/works/assignment/{id}` | Работы по заданию |

### File Analysis Service (5102)

| Method | Endpoint | Описание |
|--------|----------|---------|
| GET | `/api/health` | Проверка здоровья |
| POST | `/api/analysis/start` | Запустить анализ |
| GET | `/api/analysis/{id}/status` | Статус анализа |
| GET | `/api/reports/work/{id}` | Отчет по работе |
| GET | `/api/reports/{id}/word-cloud` | Облако слов |
| GET | `/api/reports/assignment/{id}` | Отчеты по заданию |

---


## Пример для Postman

postman_collection.json


## Документация API

### Swagger UI

- **API Gateway:** http://localhost:5100
- **File Storing:** http://localhost:5101/swagger
- **File Analysis:** http://localhost:5102/swagger


## Скрипт для тестирования

```bash
chmod +x ./test_system.sh
./test_system.sh
```

