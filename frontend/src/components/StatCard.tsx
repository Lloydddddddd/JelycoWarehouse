
import styles from "./StatCard.module.css";

import type { ReactNode } from "react";

import { Link } from "react-router-dom";
import { FiChevronRight } from "react-icons/fi";

interface StatCardProps {
  title: string;
  value: number | string;
  icon: ReactNode;
  to?: string;
}

export default function StatCard({
  title,
  value,
  icon,
  to,
}: StatCardProps) {
  const content = (
    <>
      <div className={styles.iconContainer}>
        {icon}
      </div>

      <div className={styles.content}>
        <p className={styles.title}>
          {title}
        </p>

        <h2 className={styles.value}>
          {value}
        </h2>
      </div>

      {to && (
        <FiChevronRight
          className={styles.arrow}
          aria-hidden="true"
        />
      )}
    </>
  );

  if (to) {
    return (
      <Link
        to={to}
        className={`${styles.card} ${styles.clickable}`}
      >
        {content}
      </Link>
    );
  }

  return (
    <div className={styles.card}>
      {content}
    </div>
  );
}
