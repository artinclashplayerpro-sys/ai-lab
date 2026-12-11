cmake_minimum_required(VERSION 3.16)
project(bedrock_gate1 CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# Pillar 3.2 determinism: strict IEEE-754, no fast-math, no FMA contraction.
if(MSVC)
  add_compile_options(/fp:strict)
else()
  add_compile_options(-O2 -ffp-contract=off -fno-fast-math -Wall -Wextra)
endif()

add_executable(bedrock_gate1 tests/main.cpp)
target_include_directories(bedrock_gate1 PRIVATE ${CMAKE_CURRENT_SOURCE_DIR})
