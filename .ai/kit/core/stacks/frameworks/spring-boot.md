---
id: spring-boot
title: Spring Boot
kind: framework
applies_to: []
related: [java, kotlin, sql, docker]
volatility: volatile
reviewed: 2026-12-23
sources: ["https://docs.spring.io/spring-boot/index.html", "https://docs.spring.io/spring-framework/reference/", "https://github.com/spring-projects/spring-boot/wiki", "https://github.com/spring-projects/spring-boot/wiki/Spring-Boot-4.0-Migration-Guide", "https://github.com/spring-projects/spring-boot/wiki/Spring-Boot-4.1-Release-Notes", "https://github.com/spring-projects/spring-boot/wiki/Spring-Boot-4.2-Release-Notes", "https://docs.spring.io/spring-boot/system-requirements.html", "https://spring.io/projects/spring-boot/#support", "https://api.spring.io/projects/spring-boot/generations"]
---

# Spring Boot

## Detect
- Boot version from `spring-boot-starter-parent`, the BOM, or the `org.springframework.boot` plugin; Java version from `java.version` or the Gradle toolchain.
- Tests: JUnit 5 (6 on Boot 4), Mockito, AssertJ, Testcontainers.

## Conventions
- Bind configuration to typed `@ConfigurationProperties` classes (records allowed) annotated `@Validated`, instead of scattered `@Value`.
- Validate request DTOs with `@Valid` and Bean Validation annotations; map exceptions to responses in one `@RestControllerAdvice`, returning `ProblemDetail` (RFC 9457).
- Map `@ManyToOne` and `@OneToOne` with `fetch = FetchType.LAZY` (their JPA default is eager); load what a use case needs with `JOIN FETCH`, `@EntityGraph`, or DTO projections.
- Set `spring.jpa.open-in-view=false` so lazy loading cannot leak into the web layer.
- Change schemas only through Flyway or Liquibase; keep `spring.jpa.hibernate.ddl-auto` at `validate` or `none` outside throwaway local databases.

## Verify
- Use test slices: `@WebMvcTest` with `MockMvc` for controllers, `@DataJpaTest` for repositories, `@SpringBootTest` only for full integration, Testcontainers for a real database.

## Version Notes
- Spring Boot 3.x requires Java 17+ and uses Jakarta EE namespaces (`jakarta.*`, not `javax.*`) (as of 2026-12, per the Boot 3.0 release notes).
- `@MockBean`/`@SpyBean` were deprecated in Boot 3.4 and removed in 4.0; use `@MockitoBean`/`@MockitoSpyBean`. `spring.threads.virtual.enabled=true` enables virtual threads on Java 21+ (Boot 3.2+) (as of 2026-12, per the Boot release notes and the Boot 4.0 migration guide).
- Spring Boot 4.x is built on Spring Framework 7 (7.1 from Boot 4.2) and Jakarta EE 11 (Servlet 6.1, no Undertow) and needs Java 17+. It uses Jackson 3 (`tools.jackson.*` packages; annotations stay in `com.fasterxml.jackson.annotation`) and per-technology starters: `spring-boot-starter-webmvc` replaces the deprecated `spring-boot-starter-web`, and test support comes from `spring-boot-starter-<technology>-test`. Follow the Boot 4.0 migration guide before applying 3.x examples to a 4.x project (as of 2026-12, per the Boot 4.0 migration guide and the system requirements).
- Spring Boot 4.1 (June 2026, still on Spring Framework 7.0) removes APIs deprecated in 4.0, removes the `layertools` jar mode (use `tools`), deprecates Derby support, and its Maven plugin skips test AOT processing only for `-Dmaven.test.skip`, no longer for `-DskipTests` (as of 2026-12, per the Boot 4.1 release notes).
- Spring Boot 4.2 (November 2026, Spring Framework 7.1) deprecates its `RestTemplate` support and `TestRestTemplate`; use `RestClient` and `RestTestClient`. `spring-boot-starter-amqp` now means generic AMQP 1.0, so a RabbitMQ project on AMQP 0.9 moves to `spring-boot-starter-rabbitmq`. `server.forward-headers-strategy` is deprecated in favor of `server.request.header.forwarded.strategy`, where `native` is now `web-server`; setting both properties fails startup. `X-Forwarded-Prefix` is ignored unless `server.request.header.forwarded.use-prefix` is `true`, which on Tomcat and Jetty needs the `framework` strategy. WebFlux multipart requests are limited by default (50 parts, 1 MB on disk per part) (as of 2026-12, per the Boot 4.2 release notes).
- Open-source support ends 2027-12-31 for 4.2.x, 2027-07-31 for 4.1.x, and 2026-12-31 for 4.0.x; it ended 2026-06-30 for 3.5.x, which now has commercial support only (as of 2026-12, per api.spring.io, the data behind spring.io/projects/spring-boot/#support).
