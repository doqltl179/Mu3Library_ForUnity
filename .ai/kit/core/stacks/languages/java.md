---
id: java
title: Java
kind: language
applies_to: ["**/*.java"]
related: [spring-boot, kotlin]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://docs.oracle.com/en/java/javase/", "https://openjdk.org/projects/jdk/", "https://www.oracle.com/java/technologies/java-se-support-roadmap.html", "https://docs.gradle.org/current/userguide/toolchains.html", "https://maven.apache.org/guides/"]
---

# Java

## Detect
- Java version: Gradle `java.toolchain.languageVersion` or `jvmToolchain(N)`; Maven `maven.compiler.release` or the compiler plugin's `<release>`; also `.java-version`, `.sdkmanrc`, `.tool-versions`. Use no syntax or API above it.

## Conventions
- Follow the project's nullability convention and annotate new public API with it. Return `Optional` for absent results; never use it for fields or parameters.

## Verify
- Tests: `commands.test`; narrow with `./gradlew :module:test --tests 'pkg.ClassTest'` or `./mvnw -pl module -am -Dtest=ClassTest -Dsurefire.failIfNoSpecifiedTests=false test`.

## Version Notes
- Feature releases ship every six months; recent LTS releases are 11, 17, 21, and 25 (as of 2026-10, per oracle.com Java SE support roadmap).
- Minimum release per feature: text blocks 15; records 16; sealed classes 17; pattern-matching `switch`, record patterns, virtual threads, and sequenced collections 21 (as of 2026-10, per openjdk.org JEPs).
- On JDK 21–23, blocking inside `synchronized` pins a virtual thread to its carrier; JDK 24+ removes this (JEP 491). Prefer `ReentrantLock` around blocking calls on older releases (as of 2026-10, per openjdk.org).
