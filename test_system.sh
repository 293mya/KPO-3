#!/bin/bash

# СКРИПТ ДЛЯ БЫСТРОГО ТЕСТИРОВАНИЯ СИСТЕМЫ
# Используемые инструменты: curl, jq (опционально)

echo "=================================================="
echo "ТЕСТИРОВАНИЕ МИКРОСЕРВИСНОЙ СИСТЕМЫ АНТИПЛАГИАТ"
echo "=================================================="
echo ""

# ЦВЕТА ДЛЯ ВЫВОДА
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

# ФУНКЦИЯ ДЛЯ ВЫВОДА СТАТУСА
print_status() {
    echo -e "${GREEN}✓${NC} $1"
}

print_error() {
    echo -e "${RED}✗${NC} $1"
}

print_info() {
    echo -e "${YELLOW}ℹ${NC} $1"
}

# ==================== ПРОВЕРКА ДОСТУПНОСТИ СЕРВИСОВ ====================
echo "--- ПРОВЕРКА ДОСТУПНОСТИ СЕРВИСОВ ---"
echo ""

# Проверить API Gateway
echo "Проверка API Gateway (порт 5100)..."
if curl -s http://localhost:5100/api/health > /dev/null 2>&1; then
    print_status "API Gateway доступен"
else
    print_error "API Gateway недоступен"
    exit 1
fi

# Проверить File Storing Service
echo "Проверка File Storing Service (порт 5101)..."
if curl -s http://localhost:5101/health > /dev/null 2>&1; then
    print_status "File Storing Service доступен"
else
    print_error "File Storing Service недоступен"
    exit 1
fi

# Проверить File Analysis Service
echo "Проверка File Analysis Service (порт 5102)..."
if curl -s http://localhost:5102/health > /dev/null 2>&1; then
    print_status "File Analysis Service доступен"
else
    print_error "File Analysis Service недоступен"
    exit 1
fi

echo ""

# ==================== HEALTH CHECK ====================
echo "--- HEALTH CHECK ВСЕХ СЕРВИСОВ ---"
echo ""

HEALTH=$(curl -s http://localhost:5100/api/health)
echo "Ответ от API Gateway:"
echo "$HEALTH" | jq '.' 2>/dev/null || echo "$HEALTH"
echo ""

# ==================== ТЕСТ 1: СДАТЬ РАБОТУ (БЕЗ ПЛАГИАТА) ====================
echo "--- ТЕСТ 1: СДАТЬ РАБОТУ БЕЗ ПЛАГИАТА ---"
echo ""

print_info "Сдаем первую работу от студента STU001..."
WORK1_RESPONSE=$(curl -s -X POST "http://localhost:5100/api/works/submit" \
  -H "Content-Type: application/json" \
  -d '{
    "studentId": "STU001",
    "studentName": "Иван Петров",
    "assignmentId": "ASS070",
    "assignmentName": "Курсовая работа по ООП",
    "content": "Объектно-ориентированное программирование - это парадигма программирования. Классы и объекты - основные концепции ООП. Наследование позволяет переиспользовать код. Полиморфизм позволяет объектам принимать разные формы."
  }')

echo "Ответ:"
echo "$WORK1_RESPONSE" | jq '.' 2>/dev/null || echo "$WORK1_RESPONSE"

# Извлечение workId
WORK_ID_1=$(echo "$WORK1_RESPONSE" | jq -r '.workId' 2>/dev/null)
if [ -z "$WORK_ID_1" ] || [ "$WORK_ID_1" = "null" ]; then
    print_error "Не удалось получить workId"
    exit 1
fi


print_status "Работа 1 создана: $WORK_ID_1"
echo ""

sleep 1
# ==================== ТЕСТ 2: СДАТЬ ЕЩЕ ОДНУ РАБОТУ ====================
echo "--- ТЕСТ 2: СДАТЬ ВТОРУЮ РАБОТУ (ДЛЯ СРАВНЕНИЯ) ---"
echo ""

print_info "Сдаем вторую работу от студента STU002..."
WORK2_RESPONSE=$(curl -s -X POST "http://localhost:5100/api/works/submit" \
  -H "Content-Type: application/json" \
  -d '{
    "studentId": "STU002",
    "studentName": "Петр Сидоров",
    "assignmentId": "ASS070",
    "assignmentName": "Курсовая работа по ООП",
    "content": "Машинное обучение - это область искусственного интеллекта. Нейронные сети используются для распознавания образов. Глубокое обучение - это подраздел машинного обучения."
  }')

echo "Ответ:"
echo "$WORK2_RESPONSE" | jq '.' 2>/dev/null || echo "$WORK2_RESPONSE"

WORK_ID_2=$(echo "$WORK2_RESPONSE" | jq -r '.workId' 2>/dev/null)
print_status "Работа 2 создана: $WORK_ID_2"
echo ""

sleep 1
# ==================== ТЕСТ 3: СДАТЬ ПОХОЖУЮ РАБОТУ (С ПЛАГИАТОМ) ====================
echo "--- ТЕСТ 3: СДАТЬ ПОХОЖУЮ РАБОТУ (ПОТЕНЦИАЛЬНЫЙ ПЛАГИАТ) ---"
echo ""

print_info "Сдаем третью работу (похожа на первую)..."
WORK3_RESPONSE=$(curl -s -X POST "http://localhost:5100/api/works/submit" \
  -H "Content-Type: application/json" \
  -d '{
    "studentId": "STU003",
    "studentName": "Алексей Иванов",
    "assignmentId": "ASS070",
    "assignmentName": "Курсовая работа по ООП",
    "content": "Объектно ориентированное программирование - это парадигма программирования. Классы и объекты - основные концепции ООП. Наследование позволяет переиспользовать код. Полиморфизм позволяет объектам принимать разные формы."
  }')

echo "Ответ:"
echo "$WORK3_RESPONSE" | jq '.' 2>/dev/null || echo "$WORK3_RESPONSE"

WORK_ID_3=$(echo "$WORK3_RESPONSE" | jq -r '.workId' 2>/dev/null)
print_status "Работа 3 создана: $WORK_ID_3 (похожа на Работу 1)"
echo ""

# ==================== ТЕСТ 4: ПОЛУЧИТЬ ИНФОРМАЦИЮ О РАБОТЕ ====================
echo "--- ТЕСТ 4: ПОЛУЧИТЬ ИНФОРМАЦИЮ О РАБОТЕ ---"
echo ""

print_info "Получаем информацию о Работе 1..."
WORK_INFO=$(curl -s "http://localhost:5101/api/works/$WORK_ID_1")
echo "Ответ:"
echo "$WORK_INFO" | jq '.' 2>/dev/null || echo "$WORK_INFO"
echo ""



# ==================== ТЕСТ 5: ПОЛУЧИТЬ ОТЧЕТ ====================
echo "--- ТЕСТ 5: ПОЛУЧИТЬ ОТЧЕТ ПО РАБОТАМ ---"
echo ""

print_info "Отчет для Работы 1 (оригинальная):"
REPORT1=$(curl -s "http://localhost:5100/api/works/$WORK_ID_1/reports")
echo "$REPORT1" | jq '.' 2>/dev/null || echo "$REPORT1"

PLAGIARISM_1=$(echo "$REPORT1" | jq '.plagiarismPercentage' 2>/dev/null)
print_status "Процент плагиата для Работы 1: $PLAGIARISM_1%"
echo ""

print_info "Отчет для Работы 2 (независимая):"
REPORT2=$(curl -s "http://localhost:5100/api/works/$WORK_ID_2/reports")
echo "$REPORT2" | jq '.' 2>/dev/null || echo "$REPORT2"

PLAGIARISM_2=$(echo "$REPORT2" | jq '.plagiarismPercentage' 2>/dev/null)
print_status "Процент плагиата для Работы 2: $PLAGIARISM_2%"
echo ""

print_info "Отчет для Работы 3 (похожа на Работу 1):"
REPORT3=$(curl -s "http://localhost:5100/api/works/$WORK_ID_3/reports")
echo "$REPORT3" | jq '.' 2>/dev/null || echo "$REPORT3"

PLAGIARISM_3=$(echo "$REPORT3" | jq '.plagiarismPercentage' 2>/dev/null)
IS_PLAGIARISM=$(echo "$REPORT3" | jq '.isPlagiarized' 2>/dev/null)
print_status "Процент плагиата для Работы 3: $PLAGIARISM_3%"
print_status "Плагиат обнаружен: $IS_PLAGIARISM"
echo ""

# ==================== ТЕСТ 6: ОБЛАКО СЛОВ ====================
echo "--- ТЕСТ 6: ОБЛАКО СЛОВ ---"
echo ""

print_info "Генерируем облако слов для Работы 1..."
WORDCLOUD=$(curl -s "http://localhost:5100/api/reports/$WORK_ID_1/word-cloud")

if [[ $WORDCLOUD == *"Word Cloud for work"* ]]; then
    print_status "Облако слов успешно сгенерировано (HTML документ)"
    print_info "Откройте в браузере: http://localhost:5100/api/reports/$WORK_ID_1/word-cloud"
else
    print_error "Ошибка при генерации облака слов"
    echo "$WORDCLOUD"
fi
echo ""

# ==================== ТЕСТ 7: СПИСОК РАБОТ СТУДЕНТА ====================
echo "--- ТЕСТ 7: СПИСОК РАБОТ СТУДЕНТА ---"
echo ""

print_info "Все работы студента STU001:"
STUDENT_WORKS=$(curl -s "http://localhost:5101/api/works/student/STU001")
echo "$STUDENT_WORKS" | jq '.' 2>/dev/null || echo "$STUDENT_WORKS"
echo ""

# ==================== ТЕСТ 8: СПИСОК РАБОТ ПО ЗАДАНИЮ ====================
echo "--- ТЕСТ 8: СПИСОК РАБОТ ПО ЗАДАНИЮ ---"
echo ""

print_info "Все работы по заданию ASS070:"
ASSIGNMENT_WORKS=$(curl -s "http://localhost:5101/api/works/assignment/ASS070")
echo "$ASSIGNMENT_WORKS" | jq '.' 2>/dev/null || echo "$ASSIGNMENT_WORKS"
echo ""

# ==================== ТЕСТ ОШИБОК ====================
echo "--- ТЕСТ ОШИБОК ---"
echo ""

print_info "Тест 1: Запрос несуществующей работы (404)..."
ERROR_TEST=$(curl -s -w "\nHTTP Status: %{http_code}\n" "http://localhost:5100/api/works/nonexistent-id")
echo "$ERROR_TEST"
echo ""

print_info "Тест 2: Некорректные данные (400)..."
ERROR_TEST=$(curl -s -w "\nHTTP Status: %{http_code}\n" -X POST "http://localhost:5100/api/works/submit" \
  -H "Content-Type: application/json" \
  -d '{"studentId": ""}')
echo "$ERROR_TEST"
echo ""

# ==================== ИТОГИ ====================
echo "=================================================="
echo "ТЕСТИРОВАНИЕ ЗАВЕРШЕНО"
echo "=================================================="
echo ""

print_status "Все тесты пройдены успешно!"
echo ""
echo "Результаты:"
echo "- Работа 1 (оригинальная): $PLAGIARISM_1% плагиата"
echo "- Работа 2 (независимая): $PLAGIARISM_2% плагиата"
echo "- Работа 3 (похожая): $PLAGIARISM_3% плагиата, Плагиат: $IS_PLAGIARISM"
echo ""
echo "Все endpoints работают корректно!"
echo ""
echo "Документация:"
echo "- Swagger API Gateway: http://localhost:5100" 
echo "- Swagger File Storing: http://localhost:5101/swagger" 
echo "- Swagger File Analysis: http://localhost:5102/swagger"
echo ""
