#!/bin/bash

# Email Bridge API Test Script
# This script tests all major API endpoints

BASE_URL="http://localhost:5001/api"

echo "========================================="
echo "Email Bridge API Test"
echo "========================================="
echo ""

# Test 1: Register user
echo "Test 1: Register user..."
REGISTER_RESPONSE=$(curl -s -X POST "$BASE_URL/auth/register" \
  -H "Content-Type: application/json" \
  -d '{"email":"testuser@example.com","password":"TestPassword123"}')

echo "Response: $REGISTER_RESPONSE"
JWT=$(echo $REGISTER_RESPONSE | jq -r '.token')
echo "JWT Token: ${JWT:0:50}..."
echo ""

# Test 2: Login
echo "Test 2: Login..."
LOGIN_RESPONSE=$(curl -s -X POST "$BASE_URL/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"email":"testuser@example.com","password":"TestPassword123"}')

echo "Response: $LOGIN_RESPONSE"
echo ""

# Test 3: Get email settings (should be empty)
echo "Test 3: Get email settings..."
SETTINGS_RESPONSE=$(curl -s -X GET "$BASE_URL/settings/email" \
  -H "Authorization: Bearer $JWT")

echo "Response: $SETTINGS_RESPONSE"
echo ""

# Test 4: Create API token
echo "Test 4: Create API token..."
TOKEN_RESPONSE=$(curl -s -X POST "$BASE_URL/connections" \
  -H "Authorization: Bearer $JWT" \
  -H "Content-Type: application/json" \
  -d '{"name":"Test Integration"}')

echo "Response: $TOKEN_RESPONSE"
API_TOKEN=$(echo $TOKEN_RESPONSE | jq -r '.token')
echo "API Token: ${API_TOKEN:0:50}..."
echo ""

# Test 5: List API tokens
echo "Test 5: List API tokens..."
LIST_RESPONSE=$(curl -s -X GET "$BASE_URL/connections" \
  -H "Authorization: Bearer $JWT")

echo "Response: $LIST_RESPONSE"
echo ""

echo "========================================="
echo "Basic API Tests Completed!"
echo "========================================="
echo ""
echo "Next Steps:"
echo "1. Configure email settings via UI"
echo "2. Test external API endpoints with token"
echo "3. Send test email"
echo ""
