cmake_minimum_required(VERSION 3.16)
project(bedrock_elements CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

if(MSVC)
  add_compile_options(/fp:strict)
else()
  add_compile_options(-O2 -ffp-contract=off -fno-fast-math -Wall -Wextra)
endif()

add_executable(elements_tests tests/main.cpp)
target_include_directories(elements_tests PRIVATE ${CMAKE_CURRENT_SOURCE_DIR})

add_executable(render_elements tools/render_elements.cpp)
target_include_directories(render_elements PRIVATE ${CMAKE_CURRENT_SOURCE_DIR})
