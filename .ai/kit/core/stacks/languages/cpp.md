---
id: cpp
title: C++
kind: language
applies_to: ["**/*.cpp", "**/*.cc", "**/*.cxx", "**/*.hpp", "**/*.hh", "**/*.hxx", "**/*.h", "**/*.ipp", "**/*.inl", "**/*.ixx", "**/*.cppm"]
related: [unreal]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://isocpp.org/std/status", "https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines", "https://gcc.gnu.org/projects/cxx-status.html", "https://clang.llvm.org/cxx_status.html", "https://learn.microsoft.com/en-us/cpp/overview/visual-cpp-language-conformance", "https://cmake.org/cmake/help/latest/"]
---

# C++

## Detect
- Unreal project (`*.uproject`, `*.Build.cs`): follow the `unreal` pack; its build tool, macros, and object model replace the defaults here.
- Standard: `CMAKE_CXX_STANDARD` or `target_compile_features(... cxx_std_NN)`, Meson `cpp_std`, MSBuild `<LanguageStandard>`, or `-std=`/`/std:` flags. Use no feature above it.
- Compilers and platforms in the CI matrix (GCC, Clang, MSVC); warning flags and whether warnings are errors.

## Conventions
- Headers: include guards or `#pragma once` per project style; include what you use; no `using namespace` at header scope; forward-declare to cut rebuilds.
- Changing a public class layout, inline function, or template changes the ABI; flag it when the library ships as binaries.

## Verify
- Build: `commands.build`, or `cmake --preset <name>` then `cmake --build --preset <name>`; add no new warnings.
- Run tests in a sanitizer build when the project has one: AddressSanitizer with UndefinedBehaviorSanitizer (`-fsanitize=address,undefined`); ThreadSanitizer in a separate build for concurrent code.
- When configured: `clang-tidy -p <build-dir> <files>` and `clang-format --dry-run --Werror <files>`.

## Version Notes
- Compiler and standard-library support for C++20 modules and C++23 library features (for example `std::expected`, `std::print`) varies by vendor and version; check the support tables before use (as of 2026-10, per gcc.gnu.org, clang.llvm.org, and learn.microsoft.com status pages).
- C++20 named modules need build-system support; CMake supports them from 3.28 with the Ninja and Visual Studio generators (as of 2026-10, per cmake.org).
