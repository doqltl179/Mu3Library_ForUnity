---
id: react
title: React
kind: framework
applies_to: ["**/*.jsx", "**/*.tsx"]
related: [typescript, nextjs, react-native]
volatility: volatile
reviewed: 2026-10-09
sources: ["https://react.dev/reference/rules", "https://react.dev/blog", "https://react.dev/blog/2026/09/09/react-19-3"]
---

# React

## Detect
- `react` and `react-dom` versions in `package.json`. The host decides routing and data loading (Next.js, React Native, a router library, or a plain SPA); load that pack too when one exists.
- React Compiler: `babel-plugin-react-compiler` or the framework's compiler option. When enabled, it memoizes components and hooks automatically.

## Conventions
- Add `useMemo`, `useCallback`, or `memo` only when the Profiler shows a costly render or a dependency needs a stable identity; skip manual memoization when the React Compiler is enabled.

## Version Notes
- React 19: `ref` is a regular prop on function components (`forwardRef` not needed); `ReactDOM.render` and function-component `propTypes`/`defaultProps` are removed; Actions, `useActionState`, `useOptimistic`, and `use` are available (as of 2026-10, per react.dev/blog).
- React 19.2 added `<Activity>` and `useEffectEvent`; React Compiler 1.0 is stable (as of 2026-10, per react.dev/blog). Check the installed version before using them.
- React 19.3 makes `<ViewTransition>` and Fragment refs stable. Import `ViewTransition` and `addTransitionType` from `react`; `<ViewTransition>` animates only updates inside a Transition (`startTransition`, a `<Suspense>` reveal, `useDeferredValue`) and works only in the DOM. `<Fragment ref={ref}>` yields a `FragmentInstance` (`addEventListener`, `focus`, `observeUsing`, `getClientRects`) (as of 2026-10, per react.dev/blog/2026/09/09/react-19-3). Use them only when the installed `react` is 19.3 or later.
- React 19.3 also adds `browser()` from `react-dom` (`use(browser())` suspends only during server rendering) and makes Strict Mode double-invoke effects during hydration as well (as of 2026-10, per react.dev/blog/2026/09/09/react-19-3).
