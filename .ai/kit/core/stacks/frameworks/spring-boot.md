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
- Build tool: `mvnw` with `pom.xml` (Maven) or `gradlew` with `build.gradle(.kts)` (Gradle). Always run the wrapper.
- Boot version from `spring-boot-starter-parent`, the BOM, or the `org.springframework.boot` plugin; Java version from `java.version` or the Gradle toolchain.
- Stack from starters: `web` or `webmvc` (Spring MVC) or `webflux` (reactive), `data-jpa`, `security`, `validation`, `actuator`.
- Language: Java or Kotlin sources under `src/main/`.
- Config: `application.yml`/`.properties`, profile files `application-<profile>.*`, and `@ConfigurationProperties` classes.
- Schema migrations: Flyway (`db/migration`) or Liquibase changelogs.
- Tests: JUnit 5 (6 on Boot 4), Mockito, AssertJ, Testcontainers.

## Conventions
- Use constructor injection with `final` fields; a single constructor needs no `@Autowired`. No field injection.
- Layer controller, service, repository. Controllers map HTTP to DTOs; never expose JPA entities in API responses.
- Bind configuration to typed `@ConfigurationProperties` classes (records allowed) annotated `@Validated`, instead of scattered `@Value`.
- Put `@Transactional` on public service methods that form one use case; mark query-only methods `readOnly = true`.
- Validate request DTOs with `@Valid` and Bean Validation annotations; map exceptions to responses in one `@RestControllerAdvice`, returning `ProblemDetail` (RFC 9457).
- Map `@ManyToOne` and `@OneToOne` with `fetch = FetchType.LAZY` (their JPA default is eager); load what a use case needs with `JOIN FETCH`, `@EntityGraph`, or DTO projections.
- Set `spring.jpa.open-in-view=false` so lazy loading cannot leak into the web layer.
- Change schemas only through Flyway or Liquibase; keep `spring.jpa.hibernate.ddl-auto` at `validate` or `none` outside throwaway local databases.
- Expose only the `health` and `info` actuator endpoints publicly; secure the rest.
- In WebFlux code never block an event-loop thread (JDBC, `block()`, `Thread.sleep`).

## Verify
- `commands.test` (`./mvnw test` or `./gradlew test`); `commands.build` (`./mvnw verify` or `./gradlew build`).
- Use test slices: `@WebMvcTest` with `MockMvc` for controllers, `@DataJpaTest` for repositories, `@SpringBootTest` only for full integration, Testcontainers for a real database.

## Pitfalls
- N+1 queries from lazy associations read in loops or during JSON serialization; fetch in the query and confirm with SQL logging.
- `LazyInitializationException` outside a transaction; fetch the data in the query instead of enabling open-in-view or `enable_lazy_load_no_trans`.
- `@Transactional` on a private method, or called from the same class, bypasses the proxy and has no effect; call it through another bean.
- Checked exceptions do not trigger rollback by default; declare `rollbackFor` or throw unchecked exceptions.
- Lombok `@Data` on entities generates `equals`/`hashCode`/`toString` over all fields, triggering lazy loads and recursion; use `@Getter`/`@Setter` and write `equals`/`hashCode` explicitly.
- Bidirectional associations serialized by Jackson recurse infinitely; return DTOs.
- `@SpringBootTest` for every test makes the suite slow; use the narrowest slice.

## Version Notes
- Spring Boot 3.x requires Java 17+ and uses Jakarta EE namespaces (`jakarta.*`, not `javax.*`) (as of 2026-12, per the Boot 3.0 release notes).
- `@MockBean`/`@SpyBean` were deprecated in Boot 3.4 and removed in 4.0; use `@MockitoBean`/`@MockitoSpyBean`. `spring.threads.virtual.enabled=true` enables virtual threads on Java 21+ (Boot 3.2+) (as of 2026-12, per the Boot release notes and the Boot 4.0 migration guide).
- Spring Boot 4.x is built on Spring Framework 7 (7.1 from Boot 4.2) and Jakarta EE 11 (Servlet 6.1, no Undertow) and needs Java 17+. It uses Jackson 3 (`tools.jackson.*` packages; annotations stay in `com.fasterxml.jackson.annotation`) and per-technology starters: `spring-boot-starter-webmvc` replaces the deprecated `spring-boot-starter-web`, and test support comes from `spring-boot-starter-<technology>-test`. Follow the Boot 4.0 migration guide before applying 3.x examples to a 4.x project (as of 2026-12, per the Boot 4.0 migration guide and the system requirements).
- Spring Boot 4.1 (June 2026, still on Spring Framework 7.0) removes APIs deprecated in 4.0, removes the `layertools` jar mode (use `tools`), deprecates Derby support, and its Maven plugin skips test AOT processing only for `-Dmaven.test.skip`, no longer for `-DskipTests` (as of 2026-12, per the Boot 4.1 release notes).
- Spring Boot 4.2 (November 2026, Spring Framework 7.1) deprecates its `RestTemplate` support and `TestRestTemplate`; use `RestClient` and `RestTestClient`. `spring-boot-starter-amqp` now means generic AMQP 1.0, so a RabbitMQ project on AMQP 0.9 moves to `spring-boot-starter-rabbitmq`. `server.forward-headers-strategy` is deprecated in favor of `server.request.header.forwarded.strategy`, where `native` is now `web-server`; setting both properties fails startup. `X-Forwarded-Prefix` is ignored unless `server.request.header.forwarded.use-prefix` is `true`, which on Tomcat and Jetty needs the `framework` strategy. WebFlux multipart requests are limited by default (50 parts, 1 MB on disk per part) (as of 2026-12, per the Boot 4.2 release notes).
- Open-source support ends 2027-12-31 for 4.2.x, 2027-07-31 for 4.1.x, and 2026-12-31 for 4.0.x; it ended 2026-06-30 for 3.5.x, which now has commercial support only (as of 2026-12, per api.spring.io, the data behind spring.io/projects/spring-boot/#support).
